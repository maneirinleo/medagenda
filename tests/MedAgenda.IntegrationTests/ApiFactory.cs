using Microsoft.AspNetCore.Mvc.Testing;

namespace MedAgenda.IntegrationTests;

/// <summary>Sobe a API real em memória apontando para o PostgreSQL de testes.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public ApiFactory()
    {
        var connectionString = Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
            ?? throw new InvalidOperationException(
                "Defina a variável de ambiente TEST_DB_CONNECTION com a connection string do PostgreSQL de testes.");

        // Configuração externa ao código: nada de senha no repositório
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", connectionString);
        Environment.SetEnvironmentVariable("MIGRATE_ON_STARTUP", "true");
        Environment.SetEnvironmentVariable("DOCS_ENABLED", "false");
    }
}