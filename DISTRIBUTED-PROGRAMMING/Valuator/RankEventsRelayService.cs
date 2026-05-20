using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Valuator.Redis.Abstractions;

namespace Valuator;

public sealed class RankEventsRelayService : BackgroundService
{
    private readonly IHubContext<SummaryHub> _hubContext;
    private readonly IRedisStorage _redisStorage;
    private readonly ILogger<RankEventsRelayService> _logger;

    public RankEventsRelayService(
        IHubContext<SummaryHub> hubContext,
        IRedisStorage redisStorage,
        ILogger<RankEventsRelayService> logger)
    {
        _hubContext = hubContext;
        _redisStorage = redisStorage;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RankEventsRelayService crashed, retrying in 5s");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        _logger.LogInformation("RankEventsRelayService stopped");
    }

    private async Task RunAsync(CancellationToken stoppingToken)
    {
        var factory = MiddlewareConfig.CreateRabbitFactory();

        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync();

        await channel.ExchangeDeclareAsync(
            exchange: RabbitMqEventPublisher.ExchangeName,
            type: ExchangeType.Fanout,
            durable: true,
            autoDelete: false,
            arguments: null);

        var queueDeclareResult = await channel.QueueDeclareAsync(
            queue: string.Empty,
            durable: false,
            exclusive: true,
            autoDelete: true,
            arguments: null);

        var queueName = queueDeclareResult.QueueName;

        await channel.QueueBindAsync(
            queue: queueName,
            exchange: RabbitMqEventPublisher.ExchangeName,
            routingKey: string.Empty);

        var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                var envelope = JsonSerializer.Deserialize<EventEnvelope>(json, jsonOptions);

                if (envelope?.EventType == "RankCalculated" && envelope.Rank.HasValue)
                {
                    var authorId = _redisStorage.GetTextAuthor(envelope.TextId);
                    if (!string.IsNullOrEmpty(authorId))
                    {
                        await _hubContext.Clients.Group(authorId).SendAsync(
                            "RankCalculated",
                            new { textId = envelope.TextId, rank = envelope.Rank.Value },
                            stoppingToken);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to relay event to SignalR clients");
            }

            await channel.BasicAckAsync(ea.DeliveryTag, false);
        };

        await channel.BasicConsumeAsync(
            queue: queueName,
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation("RankEventsRelayService connected to {QueueName}", queueName);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("RankEventsRelayService stopping");
        }
    }
}