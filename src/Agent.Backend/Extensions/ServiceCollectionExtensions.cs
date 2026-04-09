using Agent.Backend.Configuration;
using Agent.Backend.Repositories;
using Agent.Backend.Services;
using Agent.Backend.Plugins;
using Agent.Backend.Agents;
using Microsoft.Extensions.Options;

namespace Agent.Backend.Extensions;

/// <summary>
/// Extension methods for IServiceCollection to register ADRA services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all ADRA configuration options.
    /// </summary>
    public static IServiceCollection AddAdraConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        // Bind configuration sections to strongly-typed options
        services.Configure<OpenAIOptions>(configuration.GetSection(OpenAIOptions.SectionName));
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));
        services.Configure<MonitoringOptions>(configuration.GetSection(MonitoringOptions.SectionName));
        services.Configure<SignalROptions>(configuration.GetSection(SignalROptions.SectionName));
        services.Configure<RollbackOptions>(configuration.GetSection(RollbackOptions.SectionName));

        // Validate options on startup
        services.AddSingleton<IValidateOptions<OpenAIOptions>, OpenAIOptionsValidator>();
        services.AddSingleton<IValidateOptions<DatabaseOptions>, DatabaseOptionsValidator>();

        return services;
    }

    /// <summary>
    /// Registers all ADRA repositories with dependency injection.
    /// </summary>
    public static IServiceCollection AddAdraRepositories(this IServiceCollection services)
    {
        services.AddScoped<IPendingActionsRepository>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            return new PendingActionsRepository(options.Metadata);
        });

        services.AddScoped<IExecutionLogRepository>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            return new ExecutionLogRepository(options.Metadata);
        });

        services.AddScoped<IPerformanceMetricsRepository>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            return new PerformanceMetricsRepository(options.Metadata);
        });

        services.AddScoped<IAgentThoughtsRepository>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            return new AgentThoughtsRepository(options.Metadata);
        });

        services.AddScoped<IAuditLogRepository>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            return new AuditLogRepository(options.Metadata);
        });

        services.AddScoped<IDatabaseMonitorRepository>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            return new DatabaseMonitorRepository(options.Production);
        });

        return services;
    }

    /// <summary>
    /// Registers all ADRA services (business logic).
    /// </summary>
    public static IServiceCollection AddAdraServices(this IServiceCollection services)
    {
        services.AddScoped<IGatekeeperService, GatekeeperService>();
        services.AddScoped<IRollbackService, RollbackService>();
        services.AddHostedService<MonitoringBackgroundService>();

        return services;
    }

    /// <summary>
    /// Registers all Semantic Kernel plugins for AI agents.
    /// </summary>
    public static IServiceCollection AddAdraPlugins(this IServiceCollection services)
    {
        services.AddScoped<DatabaseMonitorPlugin>();
        services.AddScoped<ProposalPlugin>();
        services.AddScoped<SchemaAnalysisPlugin>();

        return services;
    }

    /// <summary>
    /// Registers all AI agents (requires OpenAI configuration).
    /// </summary>
    public static IServiceCollection AddAdraAgents(this IServiceCollection services)
    {
        services.AddScoped<DBAAgent>();
        services.AddScoped<SafetyAgent>();
        services.AddScoped<OrchestratorAgent>();

        return services;
    }
}

/// <summary>
/// Validator for OpenAIOptions.
/// </summary>
internal class OpenAIOptionsValidator : IValidateOptions<OpenAIOptions>
{
    public ValidateOptionsResult Validate(string? name, OpenAIOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.ModelId))
            errors.Add("OpenAI:ModelId is required");

        if (string.IsNullOrWhiteSpace(options.Endpoint))
            errors.Add("OpenAI:Endpoint is required");

        if (string.IsNullOrWhiteSpace(options.ApiKey))
            errors.Add("OpenAI:ApiKey is required (use user-secrets or Key Vault)");

        if (options.Temperature < 0 || options.Temperature > 1)
            errors.Add("OpenAI:Temperature must be between 0 and 1");

        if (options.MaxTokens <= 0)
            errors.Add("OpenAI:MaxTokens must be greater than 0");

        return errors.Count > 0
            ? ValidateOptionsResult.Fail(errors)
            : ValidateOptionsResult.Success;
    }
}

/// <summary>
/// Validator for DatabaseOptions.
/// </summary>
internal class DatabaseOptionsValidator : IValidateOptions<DatabaseOptions>
{
    public ValidateOptionsResult Validate(string? name, DatabaseOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Production))
            errors.Add("ConnectionStrings:Production is required");

        if (string.IsNullOrWhiteSpace(options.Metadata))
            errors.Add("ConnectionStrings:Metadata is required");

        if (options.CommandTimeoutSeconds <= 0)
            errors.Add("Database:CommandTimeoutSeconds must be greater than 0");

        return errors.Count > 0
            ? ValidateOptionsResult.Fail(errors)
            : ValidateOptionsResult.Success;
    }
}
