using Agent.Backend.Repositories;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.Debug()
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container
builder.Services.AddControllers();

// Add API documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "ADRA API",
        Version = "v1",
        Description = "Autonomous Database Reliability Agent - AI-powered database optimization"
    });
});

// Add CORS (configure for your frontend URL)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173") // Vite default port
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Add SignalR
builder.Services.AddSignalR();

// Add Health Checks
builder.Services.AddHealthChecks()
    .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());

// Register Repositories (TODO: Move to Extensions/ServiceCollectionExtensions.cs)
var metadataConnectionString = builder.Configuration.GetConnectionString("Metadata")
    ?? throw new InvalidOperationException("Metadata connection string not found");

var productionConnectionString = builder.Configuration.GetConnectionString("Production")
    ?? throw new InvalidOperationException("Production connection string not found");

builder.Services.AddScoped<IPendingActionsRepository>(_ =>
    new PendingActionsRepository(metadataConnectionString));

builder.Services.AddScoped<IExecutionLogRepository>(_ =>
    new ExecutionLogRepository(metadataConnectionString));

builder.Services.AddScoped<IPerformanceMetricsRepository>(_ =>
    new PerformanceMetricsRepository(metadataConnectionString));

builder.Services.AddScoped<IAgentThoughtsRepository>(_ =>
    new AgentThoughtsRepository(metadataConnectionString));

builder.Services.AddScoped<IAuditLogRepository>(_ =>
    new AuditLogRepository(metadataConnectionString));

builder.Services.AddScoped<IDatabaseMonitorRepository>(_ =>
    new DatabaseMonitorRepository(productionConnectionString));

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "ADRA API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseSerilogRequestLogging();

app.UseAuthorization();

app.MapControllers();

// Map Health Check endpoint
app.MapHealthChecks("/health");

// Map SignalR hubs (will be added later)
// app.MapHub<ThoughtStreamHub>("/hubs/thoughtstream");

Log.Information("ADRA Backend API starting up...");

try
{
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
