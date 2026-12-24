using System.Text.Json;
using Confluent.Kafka;
using HelpDeskService.Api.Events;
using HelpDeskService.Api.Services;
using Microsoft.Extensions.Options;

namespace HelpDeskService.Api.Kafka;

/// <summary>
/// Publishes <see cref="TicketStatusChangedEvent"/> messages to Apache Kafka using <see cref="IProducer{TKey, TValue}"/>.
/// </summary>
public class KafkaTicketStatusEventProducer(
    IProducer<string, string> producer,
    IOptions<KafkaOptions> options,
    ILogger<KafkaTicketStatusEventProducer> logger) : ITicketStatusEventProducer
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task PublishStatusChangedAsync(
        TicketStatusChangedEvent statusChangedEvent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(statusChangedEvent);

        var payload = JsonSerializer.Serialize(statusChangedEvent, SerializerOptions);
        var message = new Message<string, string>
        {
            Key = statusChangedEvent.TicketId.ToString(),
            Value = payload
        };

        var result = await producer.ProduceAsync(options.Value.Topic, message, cancellationToken);
        logger.LogDebug(
            "Published TicketStatusChangedEvent for ticket {TicketId} to {TopicPartitionOffset}",
            statusChangedEvent.TicketId,
            result.TopicPartitionOffset);
    }
}
