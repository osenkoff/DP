using RabbitMQ.Client;
using System.Text;

namespace Valuator;

public class RabbitMqProducer : IMessageSender, IDisposable
{
    private readonly IConnection _connection;
    private readonly IChannel _channel;        // IModel → IChannel
    private const string QueueName = "rank_calculation";

    public RabbitMqProducer()
    {
        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOSTNAME") ?? "localhost"
        };

        // в v7 всё async, создаём синхронно через .GetAwaiter().GetResult()
        _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
        _channel = _connection.CreateChannelAsync().GetAwaiter().GetResult();

        _channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null).GetAwaiter().GetResult();
    }

    public void SendRankCalculationTask(string id)
    {
        var body = Encoding.UTF8.GetBytes(id);

        var props = new BasicProperties
        {
            Persistent = true
        };

        _channel.BasicPublishAsync(
            exchange: "",
            routingKey: QueueName,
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