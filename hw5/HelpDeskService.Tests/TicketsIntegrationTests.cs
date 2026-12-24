using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HelpDeskService.Api.DTOs;
using HelpDeskService.Tests.Fixtures;

namespace HelpDeskService.Tests;

public class TicketsIntegrationTests(PostgreSqlWebApplicationFactory factory)
    : IClassFixture<PostgreSqlWebApplicationFactory>, IAsyncLifetime
{
    private readonly HttpClient _client = factory.CreateClient();

    public Task InitializeAsync() => factory.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task OpenApiSpecification_ReturnsDocumentWithAllTicketEndpoints()
    {
        var response = await _client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        var paths = document.RootElement.GetProperty("paths");

        Assert.True(paths.TryGetProperty("/tickets", out _));
        Assert.True(paths.TryGetProperty("/tickets/{id}", out _));
        Assert.True(paths.TryGetProperty("/tickets/{id}/status", out _));
        Assert.True(paths.TryGetProperty("/tickets/{id}/comments", out _));
    }

    [Fact]
    public async Task SwaggerUi_ReturnsHtmlPage()
    {
        var response = await _client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Swagger UI", html);

        var initializerResponse = await _client.GetAsync("/swagger/index.js");
        Assert.Equal(HttpStatusCode.OK, initializerResponse.StatusCode);
        var initializerJs = await initializerResponse.Content.ReadAsStringAsync();
        Assert.Contains("/openapi/v1.json", initializerJs);
    }

    [Fact]
    public async Task CreateTicket_ValidRequest_ReturnsCreatedWithNewStatusAndPersists()
    {
        var request = new CreateTicketRequest
        {
            Title = "Cannot access email",
            Description = "Outlook fails to authenticate."
        };

        var createResponse = await _client.PostAsJsonAsync("/tickets", request);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<TicketResponse>();
        Assert.NotNull(created);
        Assert.True(created!.Id > 0);
        Assert.Equal("NEW", created.Status);
        Assert.Equal("Cannot access email", created.Title);
        Assert.Equal("Outlook fails to authenticate.", created.Description);

        var getResponse = await _client.GetAsync($"/tickets/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<TicketResponse>();
        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched!.Id);
        Assert.Equal("NEW", fetched.Status);
    }

    [Fact]
    public async Task CreateTicket_EmptyTitle_ReturnsBadRequest()
    {
        var request = new CreateTicketRequest
        {
            Title = "   ",
            Description = "Valid description"
        };

        var response = await _client.PostAsJsonAsync("/tickets", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAllTickets_ReturnsAllCreatedTickets()
    {
        await _client.PostAsJsonAsync("/tickets", new CreateTicketRequest
        {
            Title = "First ticket",
            Description = "First description"
        });
        await _client.PostAsJsonAsync("/tickets", new CreateTicketRequest
        {
            Title = "Second ticket",
            Description = "Second description"
        });

        var response = await _client.GetAsync("/tickets");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tickets = await response.Content.ReadFromJsonAsync<List<TicketResponse>>();
        Assert.NotNull(tickets);
        Assert.Equal(2, tickets!.Count);
        Assert.Contains(tickets, t => t.Title == "First ticket");
        Assert.Contains(tickets, t => t.Title == "Second ticket");
    }

    [Fact]
    public async Task GetTicketById_NonExistentId_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/tickets/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetTicketById_NonPositiveId_ReturnsBadRequest()
    {
        var response = await _client.GetAsync("/tickets/0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTicketStatus_ValidStatus_UpdatesAndPersists()
    {
        var createResponse = await _client.PostAsJsonAsync("/tickets", new CreateTicketRequest
        {
            Title = "Broken keyboard",
            Description = "Spacebar is stuck."
        });
        var created = await createResponse.Content.ReadFromJsonAsync<TicketResponse>();
        Assert.NotNull(created);

        var updateResponse = await _client.PutAsJsonAsync(
            $"/tickets/{created!.Id}/status",
            new UpdateTicketStatusRequest { Status = "IN_PROGRESS" });

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<TicketResponse>();
        Assert.NotNull(updated);
        Assert.Equal("IN_PROGRESS", updated!.Status);

        var getResponse = await _client.GetAsync($"/tickets/{created.Id}");
        var fetched = await getResponse.Content.ReadFromJsonAsync<TicketResponse>();
        Assert.NotNull(fetched);
        Assert.Equal("IN_PROGRESS", fetched!.Status);
    }

    [Fact]
    public async Task UpdateTicketStatus_InvalidStatus_ReturnsBadRequest()
    {
        var createResponse = await _client.PostAsJsonAsync("/tickets", new CreateTicketRequest
        {
            Title = "Network issue",
            Description = "Packet loss."
        });
        var created = await createResponse.Content.ReadFromJsonAsync<TicketResponse>();
        Assert.NotNull(created);

        var response = await _client.PutAsJsonAsync(
            $"/tickets/{created!.Id}/status",
            new UpdateTicketStatusRequest { Status = "INVALID_STATUS" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTicketStatus_MissingTicket_ReturnsNotFound()
    {
        var response = await _client.PutAsJsonAsync(
            "/tickets/999999/status",
            new UpdateTicketStatusRequest { Status = "CLOSED" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddAndGetComments_PersistsCommentsInOrder()
    {
        var createResponse = await _client.PostAsJsonAsync("/tickets", new CreateTicketRequest
        {
            Title = "Slow laptop",
            Description = "High CPU usage."
        });
        var created = await createResponse.Content.ReadFromJsonAsync<TicketResponse>();
        Assert.NotNull(created);

        var comment1Response = await _client.PostAsJsonAsync(
            $"/tickets/{created!.Id}/comments",
            new CreateCommentRequest { Text = "Checking background processes." });
        Assert.Equal(HttpStatusCode.Created, comment1Response.StatusCode);

        var comment2Response = await _client.PostAsJsonAsync(
            $"/tickets/{created.Id}/comments",
            new CreateCommentRequest { Text = "Updated drivers and rebooted." });
        Assert.Equal(HttpStatusCode.Created, comment2Response.StatusCode);

        var getCommentsResponse = await _client.GetAsync($"/tickets/{created.Id}/comments");
        Assert.Equal(HttpStatusCode.OK, getCommentsResponse.StatusCode);

        var comments = await getCommentsResponse.Content.ReadFromJsonAsync<List<CommentResponse>>();
        Assert.NotNull(comments);
        Assert.Equal(2, comments!.Count);
        Assert.Equal("Checking background processes.", comments[0].Text);
        Assert.Equal("Updated drivers and rebooted.", comments[1].Text);
    }

    [Fact]
    public async Task AddComment_EmptyText_ReturnsBadRequest()
    {
        var createResponse = await _client.PostAsJsonAsync("/tickets", new CreateTicketRequest
        {
            Title = "Monitor flickers",
            Description = "HDMI cable issue."
        });
        var created = await createResponse.Content.ReadFromJsonAsync<TicketResponse>();
        Assert.NotNull(created);

        var response = await _client.PostAsJsonAsync(
            $"/tickets/{created!.Id}/comments",
            new CreateCommentRequest { Text = "   " });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Comments_MissingTicket_ReturnsNotFound()
    {
        var postResponse = await _client.PostAsJsonAsync(
            "/tickets/999999/comments",
            new CreateCommentRequest { Text = "Hello" });
        Assert.Equal(HttpStatusCode.NotFound, postResponse.StatusCode);

        var getResponse = await _client.GetAsync("/tickets/999999/comments");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateTicketStatus_StatusChangedThenRepeated_LogsKafkaNotificationOnlyOnce()
    {
        var createResponse = await _client.PostAsJsonAsync("/tickets", new CreateTicketRequest
        {
            Title = "Kafka notification test",
            Description = "Verify produce and consume on status change."
        });
        createResponse.EnsureSuccessStatusCode();
        var created = await createResponse.Content.ReadFromJsonAsync<TicketResponse>();
        Assert.NotNull(created);

        var expectedNotification = $"Обращение №{created!.Id}: NEW → IN_PROGRESS";
        var countBefore = factory.LogRecorder.CountMatching(expectedNotification);

        var firstUpdate = await _client.PutAsJsonAsync(
            $"/tickets/{created.Id}/status",
            new UpdateTicketStatusRequest { Status = "IN_PROGRESS" });
        Assert.Equal(HttpStatusCode.OK, firstUpdate.StatusCode);

        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < deadline &&
               factory.LogRecorder.CountMatching(expectedNotification) <= countBefore)
        {
            await Task.Delay(100);
        }

        var countAfterFirst = factory.LogRecorder.CountMatching(expectedNotification);
        Assert.Equal(countBefore + 1, countAfterFirst);

        var anyPrefix = $"Обращение №{created.Id}:";
        var totalTicketNotificationsBeforeRepeat = factory.LogRecorder.CountMatching(anyPrefix);

        var repeatUpdate = await _client.PutAsJsonAsync(
            $"/tickets/{created.Id}/status",
            new UpdateTicketStatusRequest { Status = "IN_PROGRESS" });
        Assert.Equal(HttpStatusCode.OK, repeatUpdate.StatusCode);

        await Task.Delay(1500);
        Assert.Equal(totalTicketNotificationsBeforeRepeat, factory.LogRecorder.CountMatching(anyPrefix));
    }
}
