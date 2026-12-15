using System.Diagnostics;
using System.Text.Json.Serialization;
using MedAgenda.Api.Endpoints;
using MedAgenda.Api.ErrorHandling;
using MedAgenda.Api.Services;
using MedAgenda.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Logs estruturados (JSON) no stdout: fáceis de coletar com Docker, Loki, ELK...
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = false;
    options.UseUtcTimestamp = true;
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
});

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Defina a variável de ambiente ConnectionStrings__Default.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<AppointmentService>();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddDbContextCheck<MedAgendaDbContext>("postgres");

var app = builder.Build();

// Log de cada requisição: método, rota, status e duração
app.Use(async (context, next) =>
{
    var stopwatch = Stopwatch.StartNew();
    await next();
    stopwatch.Stop();
    app.Logger.LogInformation(
        "HTTP {Method} {Path} respondeu {StatusCode} em {ElapsedMs}ms",
        context.Request.Method, context.Request.Path.Value,
        context.Response.StatusCode, stopwatch.ElapsedMilliseconds);
});

app.UseExceptionHandler();

// Aplica as migrations ao iniciar quando MIGRATE_ON_STARTUP=true
if (app.Configuration.GetValue<bool>("MIGRATE_ON_STARTUP"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<MedAgendaDbContext>().Database.Migrate();
}

// Documentação interativa (desative com DOCS_ENABLED=false)
if (app.Configuration.GetValue("DOCS_ENABLED", true))
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
// Rastreabilidade: versão e commit da imagem em execução (preenchidos pelo pipeline)
var appVersion = app.Configuration["APP_VERSION"] ?? "dev";
var gitSha = app.Configuration["GIT_SHA"] ?? "unknown";
app.MapGet("/version", () => Results.Ok(new { name = "MedAgenda API", version = appVersion, gitSha }))
    .WithTags("Operação");
    
// Observabilidade: /health/live = processo vivo; /health = vivo + banco de dados
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health");

app.MapGet("/", () => Results.Redirect("/scalar/v1")).ExcludeFromDescription();
app.MapPatientEndpoints();
app.MapDoctorEndpoints();
app.MapAppointmentEndpoints();

app.Logger.LogInformation("MedAgenda API iniciada");
app.Run();

// Necessário para os testes de integração (Etapa 4).
public partial class Program { }