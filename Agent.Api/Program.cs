using Application.AccountPlanning.Services;
using Application.Proposals;
using Application.Shared;
using Domain.Interfaces;
using Infrastructure.DependencyInjection;
using Infrastructure.Persistence;
using Infrastructure.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ── JWT Authentication ───────────────────────────────────────────────────────
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Configura 'Jwt:Secret' en user secrets.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = builder.Configuration["Jwt:Issuer"]   ?? "tns-agents",
            ValidAudience            = builder.Configuration["Jwt:Audience"] ?? "tns-agents-fe",
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

builder.Services.AddAuthorization();

// ── HttpClient para llamadas a GitHub API ────────────────────────────────────
builder.Services.AddHttpClient("GitHub", client =>
{
    client.DefaultRequestHeaders.Add("User-Agent", "tns-agents-orchestrator");
});

// ── CORS ───
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularPortal", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Add services to the container.

// Lee la connection string del mismo bloque de configuración que EntryPoints.Web
var sqlConnectionString = builder.Configuration["Infrastructure:SqlConnectionString"]
    ?? builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "Configura 'Infrastructure:SqlConnectionString' en appsettings.");

var openAiApiKey = builder.Configuration["Infrastructure:OpenAiApiKey"]
    ?? throw new InvalidOperationException(
        "Configura 'Infrastructure:OpenAiApiKey' en appsettings.");

builder.Services.AddSingleton<IProposalRepository>(sp =>
    new ProposalRepository(
        sqlConnectionString,
        sp.GetRequiredService<ILogger<ProposalRepository>>()
    ));

// KernelConfig + MetricsExtractor para el fallback de extracción de métricas vía LLM
var openAiModel = builder.Configuration["Infrastructure:OpenAiModel"] ?? "gpt-4o-mini";
builder.Services.AddSingleton(new KernelConfig
{
    ApiKey = openAiApiKey,
    DeploymentName = openAiModel
});
builder.Services.AddSingleton<MetricsExtractor>();

builder.Services.AddSingleton<IProposalService, ProposalService>();

// ── Background Jobs (polling endpoint) ──────────────────────────────────────
builder.Services.AddSingleton<IBackgroundJobRepository>(sp =>
    new BackgroundJobRepository(
        sqlConnectionString,
        sp.GetRequiredService<ILogger<BackgroundJobRepository>>()
    ));
builder.Services.AddSingleton<IBackgroundJobService, BackgroundJobService>();

// ── Account Planning — Clientes ─────────────────────────────────────────────
builder.Services.AddSingleton<IClientRepository>(sp =>
    new ClientRepository(
        sqlConnectionString,
        sp.GetRequiredService<ILogger<ClientRepository>>()
    ));
builder.Services.AddSingleton<IClientService, ClientService>();

// ── Account Planning — Sesiones ─────────────────────────────────────────────
builder.Services.AddSingleton<IPlanningSessionRepository>(sp =>
    new PlanningSessionRepository(
        sqlConnectionString,
        sp.GetRequiredService<ILogger<PlanningSessionRepository>>()
    ));
builder.Services.AddSingleton<IPlanningSessionService, PlanningSessionService>();

// ── Account Planning — Research Results ─────────────────────────────────────
builder.Services.AddSingleton<IResearchResultRepository>(sp =>
    new ResearchResultRepository(
        sqlConnectionString,
        sp.GetRequiredService<ILogger<ResearchResultRepository>>()
    ));

// ── Knowledge Base (Qdrant ingestion) ────────────────────────────────────────
var kbConfig = builder.Configuration
    .GetSection("KnowledgeBase")
    .Get<KnowledgeBaseConfig>() ?? new KnowledgeBaseConfig();

builder.Services.AddKnowledgeBase(kbConfig, openAiApiKey);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Usa el CORS antes del routing
app.UseCors("AngularPortal");

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
