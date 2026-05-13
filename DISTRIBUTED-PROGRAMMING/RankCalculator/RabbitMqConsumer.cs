using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using Valuator;
using Valuator.Redis.Abstractions;

public class RabbitMqConsumer
{
    private readonly IRedisStorage _redis;
    private readonly IEventPublisher _eventPublisher;
    private const string QueueName = "rank_calculation";

    public RabbitMqConsumer(IRedisStorage redis, IEventPublisher eventPublisher)
    {
        _redis = redis;
        _eventPublisher = eventPublisher;
    }

    public void Start()
    {
        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOSTNAME") ?? "localhost"
        };

        var connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
        var channel = connection.CreateChannelAsync().GetAwaiter().GetResult();

        channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false).GetAwaiter().GetResult();

        channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false)
            .GetAwaiter().GetResult();

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (model, ea) =>
        {
            var id = Encoding.UTF8.GetString(ea.Body.ToArray());
            var ct = CancellationToken.None;

            Console.WriteLine($"Processing {id}");

            var text = _redis.Load("TEXT-" + id);

            if (text == null)
            {
                Console.WriteLine("TEXT not found, requeue");
                await channel.BasicNackAsync(deliveryTag: ea.DeliveryTag, multiple: false, requeue: true);
                return;
            }

            var interval = TimeSpan.FromSeconds(Random.Shared.Next(3, 15));
            Console.WriteLine($"Waiting {interval}");
            await Task.Delay(interval, ct);

            var rank = CalculateRank(text);
            _redis.Store("RANK-" + id, rank.ToString());
            _eventPublisher.PublishRankCalculated(id, rank);

            Console.WriteLine($"Done: RANK-{id} = {rank}");

            await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
        };

        channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer
        ).GetAwaiter().GetResult();

        Console.WriteLine("Waiting for messages...");
    }

    private static double CalculateRank(string text)
    {
        if (text.Length == 0)
            return 0;

        var notLetterCount = text.Count(ch => !char.IsLetter(ch));
        return (double)notLetterCount / text.Length;
    }
}