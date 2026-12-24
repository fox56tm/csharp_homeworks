using System.Collections.Concurrent;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using HelpDeskService.Api.Data;
using HelpDeskService.Api.Kafka;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace HelpDeskService.Tests.Fixtures;

/// <summary>
/// WebApplicationFactory fixture configured to run against PostgreSQL and Apache Kafka.
/// </summary>
public class PostgreSqlWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _testGroupId = $"helpdesk-test-{Guid.NewGuid():N}";
    private readonly string _testTopic = $"ticket-status-changed-test-{Guid.NewGuid():N}";

    public string ConnectionString { get; } =
        Environment.GetEnvironmentVariable("TEST_DB_CONNECTION_STRING")
        ?? "Host=localhost;Port=5433;Database=helpdesk_test;Username=postgres;Password=postgres";

    public string KafkaBootstrapServers { get; } =
        Environment.GetEnvironmentVariable("TEST_KAFKA_BOOTSTRAP_SERVERS")
        ?? "localhost:9092";

    public RecordingLoggerProvider LogRecorder { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
        builder.UseSetting("Kafka:BootstrapServers", KafkaBootstrapServers);
        builder.UseSetting("Kafka:Topic", _testTopic);
        builder.UseSetting("Kafka:GroupId", _testGroupId);

        builder.ConfigureLogging(logging =>
        {
            logging.AddProvider(LogRecorder);
        });
    }

    public async Task InitializeAsync()
    {
        await EnsureDatabaseExistsAsync();
        await EnsureKafkaTopicExistsAsync();
        _ = Services;
        await ResetDatabaseAsync();
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE comments, tickets RESTART IDENTITY CASCADE;");
    }

    public new async Task DisposeAsync()
    {
        LogRecorder.Dispose();
        await base.DisposeAsync();
        await DeleteKafkaTopicAsync();
    }

    private async Task EnsureKafkaTopicExistsAsync()
    {
        using var adminClient = new AdminClientBuilder(new AdminClientConfig
        {
            BootstrapServers = KafkaBootstrapServers
        }).Build();

        try
        {
            await adminClient.CreateTopicsAsync(
            [
                new TopicSpecification
                {
                    Name = _testTopic,
                    NumPartitions = 1,
                    ReplicationFactor = 1
                }
            ]);
        }
        catch (CreateTopicsException ex) when (ex.Results.All(r => r.Error.Code == ErrorCode.TopicAlreadyExists))
        {
            // Ignore if already exists.
        }
    }

    private async Task DeleteKafkaTopicAsync()
    {
        try
        {
            using var adminClient = new AdminClientBuilder(new AdminClientConfig
            {
                BootstrapServers = KafkaBootstrapServers
            }).Build();
            await adminClient.DeleteTopicsAsync([_testTopic]);
        }
        catch
        {
            // Best-effort cleanup.
        }
    }

    private async Task EnsureDatabaseExistsAsync()
    {
        var csBuilder = new NpgsqlConnectionStringBuilder(ConnectionString);
        var targetDatabase = csBuilder.Database;
        if (string.IsNullOrWhiteSpace(targetDatabase))
        {
            return;
        }

        csBuilder.Database = "postgres";

        await using var connection = new NpgsqlConnection(csBuilder.ConnectionString);
        await connection.OpenAsync();

        await using var existsCmd = new NpgsqlCommand(
            "SELECT 1 FROM pg_database WHERE datname = @name;",
            connection);
        existsCmd.Parameters.AddWithValue("name", targetDatabase);

        var exists = await existsCmd.ExecuteScalarAsync() is not null;
        if (!exists)
        {
            var safeDbName = targetDatabase.Replace("\"", "\"\"");
            await using var createCmd = new NpgsqlCommand(
                $"CREATE DATABASE \"{safeDbName}\";",
                connection);
            await createCmd.ExecuteNonQueryAsync();
        }
    }
}

public sealed class RecordingLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentQueue<string> _messages = new();

    public ILogger CreateLogger(string categoryName) => new RecordingLogger(categoryName, _messages);

    public int CountMatching(string substring) =>
        _messages.Count(m => m.Contains(substring, StringComparison.Ordinal));

    public void Dispose()
    {
    }

    private sealed class RecordingLogger(string categoryName, ConcurrentQueue<string> messages) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) =>
            categoryName == typeof(TicketStatusChangedConsumer).FullName;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                messages.Enqueue(formatter(state, exception));
            }
        }
    }
}
