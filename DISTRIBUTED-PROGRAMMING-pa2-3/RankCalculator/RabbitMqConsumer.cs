using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using Valuator;

public class RabbitMqConsumer
{
    private readonly IRedisStorage _redis;
    private const string QueueName = "rank_calculation";

    public RabbitMqConsumer(IRedisStorage redis)
    {
        _redis = redis;
    }

    public void Start()
    {
        var factory = new ConnectionFactory() { HostName = "localhost" };

        var connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
        var channel = connection.CreateChannelAsync().GetAwaiter().GetResult();

        channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
        ).GetAwaiter().GetResult();

        channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false)
            .GetAwaiter().GetResult();

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (model, ea) =>
        {
            var id = Encoding.UTF8.GetString(ea.Body.ToArray());

            Console.WriteLine($"Processing {id}");

            var text = _redis.Load("TEXT-" + id);

            if (text == null)
            {
                Console.WriteLine("TEXT not found");
                await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
                return;
            }

            var rank = CalculateRank(text);
            _redis.Store("RANK-" + id, rank.ToString());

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

    private double CalculateRank(string text)
    {
        var notLetterCount = text.Count(ch => !char.IsLetter(ch));
        return (double)notLetterCount / text.Length;
    }
}