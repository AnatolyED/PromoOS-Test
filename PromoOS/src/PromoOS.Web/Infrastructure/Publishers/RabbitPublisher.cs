using Microsoft.Extensions.Options;
using PromoOS.Web.Contracts;
using PromoOS.Web.Infrastructure.Options;
using PromoOS.Web.Infrastructure.Publishers.Repositories;
using RabbitMQ.Client;
using System.Text.Json;

namespace PromoOS.Web.Infrastructure.Publishers;

public class RabbitPublisher : IRabbitPublisher, IHostedService, IAsyncDisposable
{
    private readonly RabbitOptions _options;
    private readonly ILogger<RabbitPublisher> _logger;

    private IConnection? _connection;
    private IChannel? _chanel;

    public RabbitPublisher(IOptions<RabbitOptions> options, ILogger<RabbitPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task PublishAsync(TaskCompletedEvent publish, CancellationToken cancellationToken)
    {
        if (_chanel == null)
        {
            _logger.LogWarning("Cannot publish TaskCompletedEvent because the channel is not initialized.");

            return;
        }

        try
        {
            var body = JsonSerializer.SerializeToUtf8Bytes(publish);

            var properties = new BasicProperties { DeliveryMode = DeliveryModes.Persistent };

            await _chanel.BasicPublishAsync(
                exchange: "task.events",
                routingKey: "task.completed",
                mandatory: false,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);

            _logger.LogInformation("Published TaskCompletedEvent with TaskId: {TaskId}", publish.TaskId);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error publishing TaskCompletedEvent with TaskId: {TaskId}", publish.TaskId);
        }
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            var factory = new ConnectionFactory()
            {
                HostName = _options.Host,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password,
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken);

            _chanel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

            await _chanel.ExchangeDeclareAsync(
                exchange: "task.events",
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken);

            _logger.LogInformation("RabbitPublisher started successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error starting RabbitPublisher.");
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping RabbitPublisher");

        using var cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        cancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(3));

        try
        {
            if(_chanel != null)
            {
                await _chanel.CloseAsync(cancellationTokenSource.Token);
            }
            if(_connection != null)
            {
                await _connection.CloseAsync(cancellationTokenSource.Token);
            }

            _logger.LogInformation("Rabbit connecting closed");
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Stopping RabbitPublisher timed out.");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_chanel != null)
        {
            await _chanel.DisposeAsync();
        }

        if (_connection != null)
        {
            await _connection.DisposeAsync();
        }
    }
}
