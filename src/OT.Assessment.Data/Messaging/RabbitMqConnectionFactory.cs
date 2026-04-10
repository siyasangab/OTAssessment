using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace OT.Assessment.Data.Messaging;

public sealed class RabbitMqConnectionFactory : IRabbitMqConnectionFactory
{
    private readonly RabbitMqOptions _options;

    public RabbitMqConnectionFactory(IOptions<RabbitMqOptions> options)
    {
        _options = options.Value;
    }

    public Task<IConnection> CreateConnectionAsync(CancellationToken cancellationToken = default)
    {
        ConnectionFactory factory = new()
        {
            HostName = _options.Host,
            Port = _options.Port,
            UserName = _options.Username,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost,
            Ssl = new SslOption { Enabled = _options.UseSsl }
        };

        return factory.CreateConnectionAsync(cancellationToken);
    }
}