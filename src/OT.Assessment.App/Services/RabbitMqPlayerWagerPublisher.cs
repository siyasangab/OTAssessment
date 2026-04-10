using System.Text.Json;
using Microsoft.Extensions.Options;
using OT.Assessment.Common.Contracts;
using OT.Assessment.Data.Messaging;
using RabbitMQ.Client;

namespace OT.Assessment.App.Services;

public sealed class RabbitMqPlayerWagerPublisher : IPlayerWagerPublisher, IAsyncDisposable
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly RabbitMqOptions _options;
    private readonly IRabbitMqConnectionFactory _connectionFactory;
    private readonly ILogger<RabbitMqPlayerWagerPublisher> _logger;
    private readonly SemaphoreSlim _transportLock = new(1, 1);
    private readonly SemaphoreSlim _publishLock = new(1, 1);
    private IConnection _connection;
    private IChannel _channel;

    public RabbitMqPlayerWagerPublisher(
        IOptions<RabbitMqOptions> options,
        IRabbitMqConnectionFactory connectionFactory,
        ILogger<RabbitMqPlayerWagerPublisher> logger)
    {
        _options = options.Value;
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task PublishAsync(CasinoWager request, CancellationToken cancellationToken = default)
    {
        IChannel channel = await GetChannelAsync(cancellationToken);

        byte[] body = JsonSerializer.SerializeToUtf8Bytes(request, SerializerOptions);

        await _publishLock.WaitAsync(cancellationToken);

        try
        {
            await channel.BasicPublishAsync(
                exchange: _options.ExchangeName,
                routingKey: _options.RoutingKey,
                mandatory: false,
                basicProperties: new BasicProperties
                {
                    Persistent = true,
                    ContentType = "application/json"
                },
                body: body,
                cancellationToken: cancellationToken);
        }
        finally
        {
            _publishLock.Release();
        }

        _logger.LogDebug(
            "Published wager {WagerId} to exchange {ExchangeName}",
            request.WagerId,
            _options.ExchangeName);
    }

    public async ValueTask DisposeAsync()
    {
        _transportLock.Dispose();
        _publishLock.Dispose();

        if (_channel is not null)
        {
            await _channel.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
    {
        if (_connection is { IsOpen: true } && _channel is not null)
        {
            return _channel;
        }

        await _transportLock.WaitAsync(cancellationToken);

        try
        {
            if (_connection is { IsOpen: true } && _channel is not null)
            {
                return _channel;
            }

            _connection = await _connectionFactory.CreateConnectionAsync(cancellationToken);
            _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Connected to RabbitMQ host {Host}:{Port} using exchange {ExchangeName}",
                _options.Host,
                _options.Port,
                _options.ExchangeName);

            return _channel;
        }
        finally
        {
            _transportLock.Release();
        }
    }
}