using HelpDeskService.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace HelpDeskService.Tests.Fixtures;

/// <summary>
/// WebApplicationFactory fixture configured to run against a dedicated PostgreSQL test database.
/// </summary>
public class PostgreSqlWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public string ConnectionString { get; } =
        Environment.GetEnvironmentVariable("TEST_DB_CONNECTION_STRING")
        ?? "Host=localhost;Port=5433;Database=helpdesk_test;Username=postgres;Password=postgres";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
    }

    public async Task InitializeAsync()
    {
        await EnsureDatabaseExistsAsync();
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
        await base.DisposeAsync();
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
