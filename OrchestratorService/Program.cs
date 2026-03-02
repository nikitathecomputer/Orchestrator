using Microsoft.OpenApi.Models;
using OrchestratorService.BackgroundServices;
using OrchestratorService.Clients;
using OrchestratorService.Repositories;
using OrchestratorService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "Search Orchestrator API", 
        Version = "v1",
        Description = "API для оркестрации индексации и поиска документов"
    });
});

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

builder.Services.AddSingleton<IIndexingTaskRepository, InMemoryTaskRepository>();
builder.Services.AddSingleton<ISearchEngineClient, MockSearchEngineClient>();
builder.Services.AddScoped<IOrchestratorService, OrchestratorService.Services.OrchestratorService>();

builder.Services.AddSingleton<IBackgroundTaskQueue>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<BackgroundTaskQueue>>();
    return new BackgroundTaskQueue(100, logger);
});
builder.Services.AddHostedService<QueuedHostedService>();

builder.Services.AddHealthChecks();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault() 
        ?? Guid.NewGuid().ToString();
    context.Response.Headers["X-Correlation-ID"] = correlationId;
    
    using (var scope = app.Logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
    {
        await next();
    }
});

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();