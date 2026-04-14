using Valuator;

class Program
{
    static void Main(string[] args)
    {
        var redis = new RedisStorage();

        var consumer = new RabbitMqConsumer(redis);
        consumer.Start();

        Console.ReadLine();
    }
}