using MedAgenda.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Defina a variável de ambiente ConnectionStrings__Default.");

builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

// Em ambientes controlados por variável, aplica as migrations ao iniciar.
if (app.Configuration.GetValue<bool>("MIGRATE_ON_STARTUP"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<MedAgendaDbContext>().Database.Migrate();
}

app.MapGet("/", () => "MedAgenda API");

app.Run();

// Necessário para os testes de integração (Etapa 4).
public partial class Program { }