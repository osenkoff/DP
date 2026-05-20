using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;

namespace Valuator;

/// <summary>Пароли и логины middleware — из appsettings или переменных окружения (не из кода).</summary>
public static class MiddlewareConfig
{
    public static void ApplyFromConfiguration(IConfiguration configuration)
    {
        // appsettings перекрывает старые переменные окружения (важно после смены пароля)
        SetEnv("REDIS_PASSWORD", configuration["Redis:Password"]);
        SetEnv("RABBITMQ_HOSTNAME", configuration["RabbitMQ:HostName"] ?? "localhost");
        SetEnv("RABBITMQ_USERNAME", configuration["RabbitMQ:UserName"]);
        SetEnv("RABBITMQ_PASSWORD", configuration["RabbitMQ:Password"]);
    }

    public static void ApplyFromAppSettings()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        ApplyFromConfiguration(config);
    }

    public static ConnectionFactory CreateRabbitFactory()
    {
        return new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOSTNAME") ?? "localhost",
            UserName = RequiredEnv("RABBITMQ_USERNAME"),
            Password = RequiredEnv("RABBITMQ_PASSWORD")
        };
    }

    private static string RequiredEnv(string name) =>
        Environment.GetEnvironmentVariable(name)
        ?? throw new InvalidOperationException($"Задайте переменную окружения {name} (или секцию в appsettings.json).");

    private static void SetEnv(string name, string? value)
    {
        if (!string.IsNullOrEmpty(value))
            Environment.SetEnvironmentVariable(name, value);
    }
}
