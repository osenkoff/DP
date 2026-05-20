using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Valuator.Redis.Abstractions;
using Valuator.Redis.Storage;
using Valuator.Services;

namespace Valuator;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        MiddlewareConfig.ApplyFromConfiguration(builder.Configuration);

        var keysDir = Path.Combine(builder.Environment.ContentRootPath, "DataProtection-Keys");
        Directory.CreateDirectory(keysDir);
        builder.Services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(keysDir))
            .SetApplicationName("Valuator");

        builder.Services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            o.KnownNetworks.Clear();
            o.KnownProxies.Clear();
        });

        builder.Services.AddRazorPages();
        builder.Services.AddSignalR();
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(o =>
            {
                o.LoginPath = "/login";
                o.AccessDeniedPath = "/AccessDenied";
                o.Cookie.Name = "Valuator.Auth";
            });
        builder.Services.AddAuthorization();

        builder.Services.AddSingleton<IRedisStorage>(_ => new ShardedRedisStorage(coalesceLookupLogsWhileRankPending: true));
        builder.Services.AddSingleton<IUserStore, RedisUserStore>();
        builder.Services.AddSingleton<IMessageSender, RabbitMqProducer>();
        builder.Services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
        builder.Services.AddHostedService<RankEventsRelayService>();

        var app = builder.Build();
        if (!app.Environment.IsDevelopment())
            app.UseExceptionHandler("/Error");

        app.UseForwardedHeaders();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapRazorPages();
        app.MapHub<SummaryHub>("/hubs/summary");
        app.Run();
    }
}
