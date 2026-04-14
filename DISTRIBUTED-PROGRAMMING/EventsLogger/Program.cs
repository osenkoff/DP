using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Valuator;

var instance = Environment.GetEnvironmentVariable("EVENTS_LOGGER_INSTANCE") ?? "1";

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOSTNAME") ?? "localhost"
};

using var connection = await factory.CreateConnectionAsync();
using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: RabbitMqEventPublisher.ExchangeName,
    type: ExchangeType.Fanout,
    durable: true,
    autoDelete: false,
    arguments: null);

var queueDeclareResult = await channel.QueueDeclareAsync(
    queue: string.Empty,
    durable: false,
    exclusive: false,
    autoDelete: true,
    arguments: null);

var queueName = queueDeclareResult.QueueName;

await channel.QueueBindAsync(
    queue: queueName,
    exchange: RabbitMqEventPublisher.ExchangeName,
    routingKey: string.Empty);

await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false);

var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    try
    {
        var json = Encoding.UTF8.GetString(ea.Body.ToArray());
        var env = JsonSerializer.Deserialize<EventEnvelope>(json, jsonOptions);
        if (env == null)
        {
            await channel.BasicAckAsync(ea.DeliveryTag, false);
            return;
        }

        switch (env.EventType)
        {
            case "RankCalculated":
                Console.WriteLine($"[{instance}] {env.EventType}");
                Console.WriteLine($"[{instance}] textId={env.TextId}");
                Console.WriteLine($"[{instance}] rank={env.Rank}");
                break;
            case "SimilarityCalculated":
                Console.WriteLine($"[{instance}] {env.EventType}");
                Console.WriteLine($"[{instance}] textId={env.TextId}");
                Console.WriteLine($"[{instance}] similarity={env.Similarity}");
                break;
            default:
                Console.WriteLine($"[{instance}] {env.EventType}");
                Console.WriteLine($"[{instance}] textId={env.TextId}");
                break;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[{instance}] error: {ex.Message}");
    }

    await channel.BasicAckAsync(ea.DeliveryTag, false);
};

await channel.BasicConsumeAsync(queueName, autoAck: false, consumer);

Console.WriteLine($"[{instance}] EventsLogger listening on queue {queueName}");

await Task.Delay(Timeout.Infinite);
