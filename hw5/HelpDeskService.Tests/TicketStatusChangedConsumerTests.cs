using HelpDeskService.Api.Kafka;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace HelpDeskService.Tests;

public class TicketStatusChangedConsumerTests
{
    [Fact]
    public void ProcessMessage_ValidJson_LogsFormattedNotification()
    {
        var loggerMock = new Mock<ILogger<TicketStatusChangedConsumer>>();
        var consumer = new TicketStatusChangedConsumer(
            Options.Create(new KafkaOptions()),
            loggerMock.Object);

        consumer.ProcessMessage("""{"ticketId": 42, "oldStatus": "NEW", "newStatus": "IN_PROGRESS"}""");

        loggerMock.Verify(
            l => l.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, _) =>
                    v != null && (v.ToString() ?? string.Empty).Contains("Обращение №42: NEW → IN_PROGRESS")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public void ProcessMessage_NullJson_LogsWarning()
    {
        var loggerMock = new Mock<ILogger<TicketStatusChangedConsumer>>();
        var consumer = new TicketStatusChangedConsumer(
            Options.Create(new KafkaOptions()),
            loggerMock.Object);

        consumer.ProcessMessage("null");

        loggerMock.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
