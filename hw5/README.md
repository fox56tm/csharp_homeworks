# HelpDeskService

REST API for a technical support ticket and comment management system built with ASP.NET Core, Entity Framework Core, and PostgreSQL.

## Architecture

- **Controllers** (`Controllers/TicketsController.cs`): HTTP endpoints, status codes (`200`, `201`, `400`, `404`), and DTO binding.
- **Services** (`Services/TicketService.cs`): Business logic, validation, status handling, and entity-to-DTO mapping.
- **Repositories** (`Repositories/TicketRepository.cs`): EF Core data access for `Ticket` and `Comment` entities.
- **Data** (`Data/AppDbContext.cs`, `Data/Migrations/`): EF Core `DbContext` with PostgreSQL (Npgsql) and automatic migrations on startup.

## Running PostgreSQL & Apache Kafka with Docker

```bash
docker compose up -d
```

This starts PostgreSQL (port `5433`), Apache Kafka (port `9092`), and automatically creates the `ticket-status-changed` topic.
Database data is stored in the named Docker volume `helpdesk_pgdata`, so tickets and comments persist across application restarts and container stop/start cycles (`docker compose stop` / `docker compose start`).

## Running the API

```bash
dotnet run --project HelpDeskService.Api/HelpDeskService.Api.csproj
```

On startup, EF Core automatically applies pending migrations and creates the `tickets` and `comments` tables if they do not exist.

## API Endpoints

| Method | Path | Description |
| --- | --- | --- |
| `POST` | `/tickets` | Create a new ticket (status is automatically set to `NEW`) |
| `GET` | `/tickets` | Get all tickets |
| `GET` | `/tickets/{id}` | Get a ticket by ID |
| `PUT` | `/tickets/{id}/status` | Update ticket status (`NEW`, `IN_PROGRESS`, `CLOSED`) |
| `POST` | `/tickets/{id}/comments` | Add a comment to a ticket |
| `GET` | `/tickets/{id}/comments` | Get all comments for a ticket |

## OpenAPI & Swagger UI

When the API is running:
- OpenAPI specification: `/openapi/v1.json`
- Swagger UI: `/swagger`

## Running Tests

Start PostgreSQL first (`docker compose up -d`), then run both unit and integration tests:

```bash
dotnet test HelpDeskService.slnx
```
