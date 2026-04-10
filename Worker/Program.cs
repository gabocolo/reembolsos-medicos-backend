using Worker;
using Worker.Workers;
using Serilog;
using Infrastructure.DependencyInjection;
using Infrastructure.Settings;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration((context, config) =>
    {
        config
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{context.HostingEnvironment.EnvironmentName}.json", optional: true)
            .AddEnvironmentVariables();
    })
    .UseSerilog((context, services, loggerConfig) =>
    {
        loggerConfig
            .ReadFrom.Configuration(context.Configuration)
            .WriteTo.Console(outputTemplate:
                "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}");
    })
    .ConfigureServices((context, services) =>
    {
        // Lee la sección Infrastructure del appsettings
        var infraConfig = context.Configuration
            .GetSection("Infrastructure")
            .Get<InfrastructureConfig>()
            ?? throw new InvalidOperationException(
                "Falta la sección 'Infrastructure' en appsettings.json");

        var webSearchConfig = context.Configuration
            .GetSection("WebSearch")
            .Get<WebSearchConfig>();

        // Registra todo Infrastructure (plugins, agentes, dispatcher)
        services.AddInfrastructure(infraConfig, webSearchConfig: webSearchConfig);

        // Workers específicos de Account Planning
        services.AddSingleton<DeepResearchWorker>();
        services.AddSingleton<PortfolioGenerationWorker>();

        // Registra el worker que escucha peticiones
        services.AddHostedService<AgentWorker>();
    })
    .Build();

// Corre el script SQL la primera vez si la tabla no existe
// En producción esto lo maneja un migration script separado
await EnsureDatabaseAsync(host.Services);

await host.RunAsync();

static async Task EnsureDatabaseAsync(IServiceProvider services)
{
    // Por ahora solo logueamos — en el paso de BD lo completamos
    var logger = services.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Sistema iniciando. Verificando infraestructura...");
    await Task.CompletedTask;
}