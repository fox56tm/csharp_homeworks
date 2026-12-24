using Confluent.Kafka;
using HelpDeskService.Api.Data;
using HelpDeskService.Api.Kafka;
using HelpDeskService.Api.Middleware;
using HelpDeskService.Api.Repositories;
using HelpDeskService.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<KafkaOptions>(
    builder.Configuration.GetSection(KafkaOptions.SectionName));

builder.Services.AddSingleton<IProducer<string, string>>(sp =>
{
    var kafkaOptions = sp.GetRequiredService<IOptions<KafkaOptions>>().Value;
    var config = new ProducerConfig
    {
        BootstrapServers = kafkaOptions.BootstrapServers
    };
    return new ProducerBuilder<string, string>(config).Build();
});

builder.Services.AddSingleton<ITicketStatusEventProducer, KafkaTicketStatusEventProducer>();
builder.Services.AddHostedService<TicketStatusChangedConsumer>();

builder.Services.AddScoped<ITicketRepository, TicketRepository>();
builder.Services.AddScoped<ITicketService, TicketService>();

builder.Services.AddControllers();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "HelpDeskService API";
        document.Info.Version = "v1";
        document.Info.Description = "REST API for managing technical support tickets and comments.";
        return Task.CompletedTask;
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "HelpDeskService API v1");
});

app.MapControllers();

app.Run();

public partial class Program;
