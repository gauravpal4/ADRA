using Agent.Backend.Extensions;
using Serilog;
using Agent.Backend.Hubs;
using Agent.Backend.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.Debug()
    .CreateLogger();

builder.Host.UseSerilog();

// Add ADRA configuration
builder.Services.AddAdraConfiguration(builder.Configuration);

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

// Register ADRA repositories
builder.Services.AddAdraRepositories();

// Register ADRA services (business logic)
builder.Services.AddAdraServices();

// Register Semantic Kernel plugins
builder.Services.AddAdraPlugins();

// Register AI agents (requires OpenAI API key in user-secrets)
builder.Services.AddAdraAgents();

var app = builder.Build();

// Configure the HTTP request pipeline

// 1. Exception handling (must be first!)
app.UseExceptionHandlingMiddleware();

// 2. Development-specific middleware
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

// 3. Request/Response logging
app.UseRequestResponseLogging();

// 4. Serilog request logging
app.UseSerilogRequestLogging();

// 5. Rate limiting (protect OpenAI API and database)
app.UseRateLimiting();

app.UseAuthorization();

app.MapControllers();

// Map Health Check endpoint
app.MapHealthChecks("/health");

// Map SignalR hub for real-time agent thoughts
app.MapHub<ThoughtStreamHub>("/hubs/thoughtstream");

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
