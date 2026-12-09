using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MedAgenda.Infrastructure;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<MedAgendaDbContext>
{
    public MedAgendaDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
                               ?? "Host=localhost;Database=medagenda"; // só para gerar migrations (não conecta)

        var options = new DbContextOptionsBuilder<MedAgendaDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new MedAgendaDbContext(options);
    }
}
