using MedAgenda.Api.Contracts;
using MedAgenda.Domain;
using MedAgenda.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace MedAgenda.Api.Endpoints;

public static class PatientEndpoints
{
    public static void MapPatientEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/patients").WithTags("Pacientes");

        group.MapPost("/", async (CreatePatientRequest request, MedAgendaDbContext db, TimeProvider time, CancellationToken ct) =>
        {
            var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
            var patient = Patient.Create(request.Name ?? "", request.Email ?? "", request.BirthDate, today);

            if (await db.Patients.AnyAsync(p => p.Email == patient.Email, ct))
                throw new ConflictException("Já existe um paciente com este e-mail.");

            db.Patients.Add(patient);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/patients/{patient.Id}", patient);
        });

        group.MapGet("/", async (MedAgendaDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Patients.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct)));

        group.MapGet("/{id:guid}", async (Guid id, MedAgendaDbContext db, CancellationToken ct) =>
            await db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct) is { } patient
                ? Results.Ok(patient)
                : Results.NotFound());
    }
}