using Valuator.Redis.Abstractions;
using Valuator.Redis.Storage;

namespace Valuator;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddRazorPages();
        builder.Services.AddSignalR();

        builder.Services.AddSingleton<IRedisStorage>(_ => new ShardedRedisStorage(coalesceLookupLogsWhileRankPending: true));
        builder.Services.AddSingleton<IMessageSender, RabbitMqProducer>();
        builder.Services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
        builder.Services.AddHostedService<RankEventsRelayService>();

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error");
        }
        app.UseStaticFiles();

        app.UseRouting();

        app.UseAuthorization();

        app.MapRazorPages();
        app.MapHub<SummaryHub>("/hubs/summary");

        app.Run();
    }
}
