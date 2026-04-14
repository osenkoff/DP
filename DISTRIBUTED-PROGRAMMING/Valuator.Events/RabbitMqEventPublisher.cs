using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace Valuator;

public sealed class RabbitMqEventPublisher : IEventPublisher, IDisposable
{
    public const string ExchangeName = "pa4_events";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IConnection _connection;
    private readonly IChannel _channel;

    public RabbitMqEventPublisher()
    {
        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOSTNAME") ?? "localhost"
        };

        _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
        _channel = _connection.CreateChannelAsync().GetAwaiter().GetResult();

        _channel.ExchangeDeclareAsync(
            exchange: ExchangeName,
            type: ExchangeType.Fanout,
            durable: true,
            autoDelete: false,
            arguments: null).GetAwaiter().GetResult();
    }

    public void PublishSimilarityCalculated(string textId, int similarity)
    {
        var envelope = new EventEnvelope
        {
            EventType = "SimilarityCalculated",
            TextId = textId,
            Similarity = similarity
        };
        Publish(envelope);
    }

    public void PublishRankCalculated(string textId, double rank)
    {
        var envelope = new EventEnvelope
        {
            EventType = "RankCalculated",
            TextId = textId,
            Rank = rank
        };
        Publish(envelope);
    }

    private void Publish(EventEnvelope envelope)
    {
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope, JsonOptions));
        var props = new BasicProperties { Persistent = true };

        _channel.BasicPublishAsync(
            exchange: ExchangeName,
            routingKey: string.Empty,
            mandatory: false,
            basicProperties: props,
            body: body).GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        _channel?.CloseAsync().GetAwaiter().GetResult();
        _connection?.CloseAsync().GetAwaiter().GetResult();
    }
}
