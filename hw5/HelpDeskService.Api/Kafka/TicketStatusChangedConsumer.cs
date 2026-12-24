using System.Text.Json;
using Confluent.Kafka;
using HelpDeskService.Api.Events;
using Microsoft.Extensions.Options;

namespace HelpDeskService.Api.Kafka;

/// <summary>
/// Background service that consumes ticket status change events from Kafka and logs notifications.
/// </summary>
public class TicketStatusChangedConsumer(
    IOptions<KafkaOptions> options,
    ILogger<TicketStatusChangedConsumer> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return Task.Run(() => ConsumeLoop(stoppingToken), stoppingToken);
    }

    internal void ProcessMessage(string rawPayload)
    {
        var statusChangedEvent = JsonSerializer.Deserialize<TicketStatusChangedEvent>(rawPayload, SerializerOptions);
        if (statusChangedEvent is null)
        {
            logger.LogWarning("Received empty or null TicketStatusChangedEvent payload.");
            return;
        }

        logger.LogInformation(
            "Обращение №{TicketId}: {OldStatus} → {NewStatus}",
            statusChangedEvent.TicketId,
            statusChangedEvent.OldStatus,
            statusChangedEvent.NewStatus);
    }

    private void ConsumeLoop(CancellationToken stoppingToken)
    {
        var kafkaOptions = options.Value;
        var config = new ConsumerConfig
        {
            BootstrapServers = kafkaOptions.BootstrapServers,
            GroupId = kafkaOptions.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = true,
            AllowAutoCreateTopics = false
        };

        using IConsumer<string, string> consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(kafkaOptions.Topic);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = consumer.Consume(stoppingToken);
                    if (result?.Message?.Value is null)
                    {
                        continue;
                    }

                    ProcessMessage(result.Message.Value);
                }
                catch (ConsumeException ex)
                {
                    logger.LogWarning(ex, "Kafka consume error: {Reason}", ex.Error.Reason);
                    stoppingToken.WaitHandle.WaitOne(TimeSpan.FromSeconds(1));
                }
                catch (JsonException ex)
                {
                    logger.LogWarning(ex, "Failed to deserialize Kafka message.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
        finally
        {
            consumer.Close();
        }
    }
}
