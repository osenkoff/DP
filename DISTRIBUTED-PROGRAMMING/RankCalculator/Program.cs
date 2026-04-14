using Valuator;

class Program
{
    static void Main(string[] args)
    {
        var redis = new RedisStorage();

        using var eventPublisher = new RabbitMqEventPublisher();
        var consumer = new RabbitMqConsumer(redis, eventPublisher);
        consumer.Start();

        Console.ReadLine();
    }
}