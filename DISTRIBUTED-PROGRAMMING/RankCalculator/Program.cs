using Valuator;
using Valuator.Redis.Abstractions;
using Valuator.Redis.Storage;

class Program
{
    static void Main(string[] args)
    {
        MiddlewareConfig.ApplyFromAppSettings();

        using var redis = new ShardedRedisStorage(coalesceLookupLogsWhileRankPending: false);

        using var eventPublisher = new RabbitMqEventPublisher();
        var consumer = new RabbitMqConsumer(redis, eventPublisher);
        consumer.Start();

        Console.ReadLine();
    }
}