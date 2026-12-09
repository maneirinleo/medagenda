using MedAgenda.Api.Contracts;
using MedAgenda.Domain;
using MedAgenda.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace MedAgenda.Api.Endpoints;

public static class DoctorEndpoints
{
    public static void MapDoctorEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/doctors").WithTags("Médicos");

        group.MapPost("/", async (CreateDoctorRequest request, MedAgendaDbContext db, CancellationToken ct) =>
        {
            var doctor = Doctor.Create(request.Name ?? "", request.Specialty ?? "", request.Crm ?? "");

            if (await db.Doctors.AnyAsync(d => d.Crm == doctor.Crm, ct))
                throw new ConflictException("Já existe um médico com este CRM.");

            db.Doctors.Add(doctor);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/doctors/{doctor.Id}", doctor);
        });

        group.MapGet("/", async (string? specialty, MedAgendaDbContext db, CancellationToken ct) =>
        {
            var query = db.Doctors.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(specialty))
                query = query.Where(d => d.Specialty == specialty);

            return Results.Ok(await query.OrderBy(d => d.Name).ToListAsync(ct));
        });

        group.MapGet("/{id:guid}", async (Guid id, MedAgendaDbContext db, CancellationToken ct) =>
            await db.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct) is { } doctor
                ? Results.Ok(doctor)
                : Results.NotFound());
    }
}