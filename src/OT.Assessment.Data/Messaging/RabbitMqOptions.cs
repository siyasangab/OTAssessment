using System.ComponentModel.DataAnnotations;

namespace OT.Assessment.Data.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMQ";
    public const string TopicExchangeType = "topic";

    [Required]
    public string Host { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; } = 5672;

    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string ExchangeName { get; set; } = string.Empty;

    [Required]
    public string RoutingKey { get; set; } = string.Empty;

    [Required]
    public string ExchangeType { get; set; } = TopicExchangeType;

    public string QueueName { get; set; } = string.Empty;

    public string VirtualHost { get; set; } = "/";

    public bool UseSsl { get; set; }
}