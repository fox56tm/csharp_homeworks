using HelpDeskService.Api.DTOs;
using HelpDeskService.Api.Entities;
using HelpDeskService.Api.Events;
using HelpDeskService.Api.Exceptions;
using HelpDeskService.Api.Repositories;
using HelpDeskService.Api.Services;
using Moq;

namespace HelpDeskService.Tests;

public class TicketServiceTests
{
    private readonly Mock<ITicketRepository> _repositoryMock = new();
    private readonly Mock<ITicketStatusEventProducer> _eventProducerMock = new();
    private readonly TicketService _service;

    public TicketServiceTests()
    {
        _service = new TicketService(_repositoryMock.Object, _eventProducerMock.Object);
    }

    [Fact]
    public async Task CreateTicketAsync_ValidRequest_SetsNewStatusAndReturnsDto()
    {
        var request = new CreateTicketRequest
        {
            Title = "  VPN connection fails  ",
            Description = "  Cannot connect to corporate VPN from home.  "
        };

        Ticket? savedEntity = null;
        _repositoryMock
            .Setup(r => r.AddTicketAsync(It.IsAny<Ticket>(), It.IsAny<CancellationToken>()))
            .Callback<Ticket, CancellationToken>((t, _) => savedEntity = t)
            .ReturnsAsync((Ticket t, CancellationToken _) =>
            {
                t.Id = 42;
                return t;
            });

        var result = await _service.CreateTicketAsync(request);

        Assert.NotNull(savedEntity);
        Assert.Equal(TicketStatus.New, savedEntity!.Status);
        Assert.Equal("VPN connection fails", savedEntity.Title);
        Assert.Equal("Cannot connect to corporate VPN from home.", savedEntity.Description);

        Assert.Equal(42, result.Id);
        Assert.Equal("NEW", result.Status);
        Assert.Equal("VPN connection fails", result.Title);
        Assert.Equal("Cannot connect to corporate VPN from home.", result.Description);
        _repositoryMock.Verify(r => r.AddTicketAsync(It.IsAny<Ticket>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateTicketAsync_EmptyTitle_ThrowsDomainValidationException(string title)
    {
        var request = new CreateTicketRequest
        {
            Title = title,
            Description = "Valid description"
        };

        await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateTicketAsync(request));
        _repositoryMock.Verify(r => r.AddTicketAsync(It.IsAny<Ticket>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateTicketAsync_EmptyDescription_ThrowsDomainValidationException(string description)
    {
        var request = new CreateTicketRequest
        {
            Title = "Valid title",
            Description = description
        };

        await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateTicketAsync(request));
        _repositoryMock.Verify(r => r.AddTicketAsync(It.IsAny<Ticket>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetAllTicketsAsync_ReturnsMappedTickets()
    {
        var now = DateTimeOffset.UtcNow;
        var tickets = new List<Ticket>
        {
            new() { Id = 1, Title = "Issue 1", Description = "Desc 1", Status = TicketStatus.New, CreatedAt = now, UpdatedAt = now },
            new() { Id = 2, Title = "Issue 2", Description = "Desc 2", Status = TicketStatus.InProgress, CreatedAt = now, UpdatedAt = now }
        };

        _repositoryMock
            .Setup(r => r.GetAllTicketsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(tickets);

        var result = await _service.GetAllTicketsAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal(1, result[0].Id);
        Assert.Equal("NEW", result[0].Status);
        Assert.Equal(2, result[1].Id);
        Assert.Equal("IN_PROGRESS", result[1].Status);
    }

    [Fact]
    public async Task GetTicketByIdAsync_ExistingTicket_ReturnsTicketDto()
    {
        var now = DateTimeOffset.UtcNow;
        var ticket = new Ticket
        {
            Id = 10,
            Title = "Printer broken",
            Description = "Paper jam",
            Status = TicketStatus.Closed,
            CreatedAt = now,
            UpdatedAt = now
        };

        _repositoryMock
            .Setup(r => r.GetTicketByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);

        var result = await _service.GetTicketByIdAsync(10);

        Assert.Equal(10, result.Id);
        Assert.Equal("Printer broken", result.Title);
        Assert.Equal("CLOSED", result.Status);
    }

    [Fact]
    public async Task GetTicketByIdAsync_MissingTicket_ThrowsTicketNotFoundException()
    {
        _repositoryMock
            .Setup(r => r.GetTicketByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Ticket?)null);

        await Assert.ThrowsAsync<TicketNotFoundException>(() => _service.GetTicketByIdAsync(999));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task GetTicketByIdAsync_NonPositiveId_ThrowsDomainValidationException(int id)
    {
        await Assert.ThrowsAsync<DomainValidationException>(() => _service.GetTicketByIdAsync(id));
        _repositoryMock.Verify(r => r.GetTicketByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("IN_PROGRESS", TicketStatus.InProgress, "IN_PROGRESS")]
    [InlineData("closed", TicketStatus.Closed, "CLOSED")]
    [InlineData(" NEW ", TicketStatus.New, "NEW")]
    public async Task UpdateTicketStatusAsync_ValidStatus_UpdatesAndReturnsDto(
        string requestedStatus,
        TicketStatus expectedEnum,
        string expectedString)
    {
        var now = DateTimeOffset.UtcNow.AddMinutes(-10);
        var ticket = new Ticket
        {
            Id = 5,
            Title = "Access request",
            Description = "Need DB access",
            Status = TicketStatus.New,
            CreatedAt = now,
            UpdatedAt = now
        };

        _repositoryMock
            .Setup(r => r.GetTicketByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);
        _repositoryMock
            .Setup(r => r.UpdateTicketAsync(It.IsAny<Ticket>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Ticket t, CancellationToken _) => t);

        var result = await _service.UpdateTicketStatusAsync(5, new UpdateTicketStatusRequest { Status = requestedStatus });

        Assert.Equal(expectedEnum, ticket.Status);
        Assert.Equal(expectedString, result.Status);
        Assert.True(ticket.UpdatedAt > now);
        _repositoryMock.Verify(r => r.UpdateTicketAsync(ticket, It.IsAny<CancellationToken>()), Times.Once);

        if (expectedEnum != TicketStatus.New)
        {
            _eventProducerMock.Verify(
                p => p.PublishStatusChangedAsync(
                    It.Is<TicketStatusChangedEvent>(e =>
                        e.TicketId == 5 &&
                        e.OldStatus == "NEW" &&
                        e.NewStatus == expectedString),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }
        else
        {
            _eventProducerMock.Verify(
                p => p.PublishStatusChangedAsync(It.IsAny<TicketStatusChangedEvent>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }
    }

    [Fact]
    public async Task UpdateTicketStatusAsync_SameStatus_DoesNotPublishKafkaEvent()
    {
        var now = DateTimeOffset.UtcNow.AddMinutes(-10);
        var ticket = new Ticket
        {
            Id = 8,
            Title = "Existing ticket",
            Description = "Already in progress",
            Status = TicketStatus.InProgress,
            CreatedAt = now,
            UpdatedAt = now
        };

        _repositoryMock
            .Setup(r => r.GetTicketByIdAsync(8, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);
        _repositoryMock
            .Setup(r => r.UpdateTicketAsync(It.IsAny<Ticket>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Ticket t, CancellationToken _) => t);

        var result = await _service.UpdateTicketStatusAsync(8, new UpdateTicketStatusRequest { Status = "IN_PROGRESS" });

        Assert.Equal("IN_PROGRESS", result.Status);
        _eventProducerMock.Verify(
            p => p.PublishStatusChangedAsync(It.IsAny<TicketStatusChangedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateTicketStatusAsync_RepositoryThrows_DoesNotPublishKafkaEvent()
    {
        var now = DateTimeOffset.UtcNow;
        var ticket = new Ticket
        {
            Id = 9,
            Title = "DB failure test",
            Description = "Should not publish before save",
            Status = TicketStatus.New,
            CreatedAt = now,
            UpdatedAt = now
        };

        _repositoryMock
            .Setup(r => r.GetTicketByIdAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);
        _repositoryMock
            .Setup(r => r.UpdateTicketAsync(It.IsAny<Ticket>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("DB error"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.UpdateTicketStatusAsync(9, new UpdateTicketStatusRequest { Status = "IN_PROGRESS" }));

        _eventProducerMock.Verify(
            p => p.PublishStatusChangedAsync(It.IsAny<TicketStatusChangedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateTicketStatusAsync_InvalidStatus_ThrowsDomainValidationException()
    {
        await Assert.ThrowsAsync<DomainValidationException>(() =>
            _service.UpdateTicketStatusAsync(5, new UpdateTicketStatusRequest { Status = "INVALID_STATUS" }));

        _repositoryMock.Verify(r => r.GetTicketByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _repositoryMock.Verify(r => r.UpdateTicketAsync(It.IsAny<Ticket>(), It.IsAny<CancellationToken>()), Times.Never);
        _eventProducerMock.Verify(
            p => p.PublishStatusChangedAsync(It.IsAny<TicketStatusChangedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateTicketStatusAsync_MissingTicket_ThrowsTicketNotFoundException()
    {
        _repositoryMock
            .Setup(r => r.GetTicketByIdAsync(123, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Ticket?)null);

        await Assert.ThrowsAsync<TicketNotFoundException>(() =>
            _service.UpdateTicketStatusAsync(123, new UpdateTicketStatusRequest { Status = "IN_PROGRESS" }));

        _eventProducerMock.Verify(
            p => p.PublishStatusChangedAsync(It.IsAny<TicketStatusChangedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AddCommentAsync_ValidRequest_SavesAndReturnsCommentDto()
    {
        _repositoryMock
            .Setup(r => r.TicketExistsAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _repositoryMock
            .Setup(r => r.AddCommentAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Comment c, CancellationToken _) =>
            {
                c.Id = 101;
                return c;
            });

        var result = await _service.AddCommentAsync(7, new CreateCommentRequest { Text = "  Restarted the router.  " });

        Assert.Equal(101, result.Id);
        Assert.Equal(7, result.TicketId);
        Assert.Equal("Restarted the router.", result.Text);
        _repositoryMock.Verify(r => r.AddCommentAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AddCommentAsync_EmptyText_ThrowsDomainValidationException(string text)
    {
        await Assert.ThrowsAsync<DomainValidationException>(() =>
            _service.AddCommentAsync(7, new CreateCommentRequest { Text = text }));

        _repositoryMock.Verify(r => r.AddCommentAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddCommentAsync_MissingTicket_ThrowsTicketNotFoundException()
    {
        _repositoryMock
            .Setup(r => r.TicketExistsAsync(77, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<TicketNotFoundException>(() =>
            _service.AddCommentAsync(77, new CreateCommentRequest { Text = "Any comment" }));

        _repositoryMock.Verify(r => r.AddCommentAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetCommentsByTicketIdAsync_ExistingTicket_ReturnsComments()
    {
        var now = DateTimeOffset.UtcNow;
        _repositoryMock
            .Setup(r => r.TicketExistsAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _repositoryMock
            .Setup(r => r.GetCommentsByTicketIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Comment>
            {
                new() { Id = 1, TicketId = 3, Text = "First comment", CreatedAt = now },
                new() { Id = 2, TicketId = 3, Text = "Second comment", CreatedAt = now.AddMinutes(1) }
            });

        var result = await _service.GetCommentsByTicketIdAsync(3);

        Assert.Equal(2, result.Count);
        Assert.Equal("First comment", result[0].Text);
        Assert.Equal("Second comment", result[1].Text);
    }

    [Fact]
    public async Task GetCommentsByTicketIdAsync_MissingTicket_ThrowsTicketNotFoundException()
    {
        _repositoryMock
            .Setup(r => r.TicketExistsAsync(404, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<TicketNotFoundException>(() => _service.GetCommentsByTicketIdAsync(404));
    }
}
