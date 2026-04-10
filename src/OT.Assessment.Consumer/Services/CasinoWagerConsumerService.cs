using System.Text.Json;
using Microsoft.Extensions.Options;
using OT.Assessment.Common.Contracts;
using OT.Assessment.Data.Repositories;
using OT.Assessment.Data.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using RabbitMQ.Client.Events;

namespace OT.Assessment.Consumer.Services;

public sealed class CasinoWagerConsumerService : BackgroundService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly RabbitMqOptions _options;
    private readonly IRabbitMqConnectionFactory _connectionFactory;
    private readonly ICasinoWagerWriteRepository _repository;
    private readonly ILogger<CasinoWagerConsumerService> _logger;
    private readonly SemaphoreSlim _channelLock = new(1, 1);

    private IConnection _connection;
    private IChannel _channel;
    private string _consumerTag = string.Empty;
    private CancellationToken _stoppingToken;

    public CasinoWagerConsumerService(
        IOptions<RabbitMqOptions> options,
        IRabbitMqConnectionFactory connectionFactory,
        ICasinoWagerWriteRepository repository,
        ILogger<CasinoWagerConsumerService> logger)
    {
        _options = options.Value;
        _connectionFactory = connectionFactory;
        _repository = repository;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _stoppingToken = stoppingToken;

        _connection = await _connectionFactory.CreateConnectionAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await _channel.ExchangeDeclareAsync(
            exchange: _options.ExchangeName,
            type: _options.ExchangeType,
            durable: true,
            autoDelete: false,
            arguments: null,
            noWait: false,
            cancellationToken: stoppingToken);

        await _channel.QueueDeclareAsync(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            noWait: false,
            cancellationToken: stoppingToken);

        await _channel.QueueBindAsync(
            queue: _options.QueueName,
            exchange: _options.ExchangeName,
            routingKey: _options.RoutingKey,
            arguments: null,
            noWait: false,
            cancellationToken: stoppingToken);

        AsyncEventingBasicConsumer consumer = new(_channel);
        consumer.ReceivedAsync += OnMessageReceivedAsync;

        _consumerTag = await _channel.BasicConsumeAsync(
            queue: _options.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation(
            "Consumer started for queue {QueueName} on exchange {ExchangeName} with routing key {RoutingKey}",
            _options.QueueName,
            _options.ExchangeName,
            _options.RoutingKey);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogDebug("Casino wager consumer is stopping.");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null && !string.IsNullOrWhiteSpace(_consumerTag))
        {
            try
            {
                await _channel.BasicCancelAsync(_consumerTag, false, cancellationToken);
            }
            catch (AlreadyClosedException)
            {
                _logger.LogDebug("RabbitMQ channel was already closed while cancelling the consumer.");
            }
        }

        await base.StopAsync(cancellationToken);

        if (_channel is not null)
        {
            await _channel.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        _channelLock.Dispose();
    }

    private async Task OnMessageReceivedAsync(object sender, BasicDeliverEventArgs eventArgs)
    {
        try
        {
            CasinoWager wager = JsonSerializer.Deserialize<CasinoWager>(eventArgs.Body.Span, SerializerOptions)
                ?? throw new InvalidOperationException("Received an empty wager payload.");

            await _repository.SaveAsync(wager, _stoppingToken);
            await TryAckAsync(eventArgs.DeliveryTag);
        }
        catch (OperationCanceledException) when (_stoppingToken.IsCancellationRequested)
        {
            _logger.LogDebug(
                "Message processing was canceled during shutdown for delivery tag {DeliveryTag}",
                eventArgs.DeliveryTag);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process wager message with delivery tag {DeliveryTag}", eventArgs.DeliveryTag);
            await TryNackAsync(eventArgs.DeliveryTag);
        }
    }

    private async Task TryAckAsync(ulong deliveryTag)
    {
        if (_channel is null || !_channel.IsOpen)
        {
            return;
        }

        await _channelLock.WaitAsync();

        try
        {
            if (_channel is not null && _channel.IsOpen)
            {
                await _channel.BasicAckAsync(deliveryTag, false);
            }
        }
        catch (AlreadyClosedException)
        {
            _logger.LogDebug("RabbitMQ channel closed before ack for delivery tag {DeliveryTag}", deliveryTag);
        }
        finally
        {
            _channelLock.Release();
        }
    }

    private async Task TryNackAsync(ulong deliveryTag)
    {
        if (_channel is null || !_channel.IsOpen)
        {
            return;
        }

        await _channelLock.WaitAsync();

        try
        {
            if (_channel is not null && _channel.IsOpen)
            {
                await _channel.BasicNackAsync(deliveryTag, false, false);
            }
        }
        catch (AlreadyClosedException)
        {
            _logger.LogDebug("RabbitMQ channel closed before nack for delivery tag {DeliveryTag}", deliveryTag);
        }
        finally
        {
            _channelLock.Release();
        }
    }
}