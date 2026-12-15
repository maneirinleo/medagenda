using MedAgenda.Api.Contracts;
using MedAgenda.Api.Services;
using MedAgenda.Domain;
using MedAgenda.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace MedAgenda.Api.Endpoints;

public static class AppointmentEndpoints
{
    public static void MapAppointmentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/appointments").WithTags("Consultas");

        group.MapPost("/", async (ScheduleAppointmentRequest request, AppointmentService service, CancellationToken ct) =>
        {
            var appointment = await service.ScheduleAsync(
                request.PatientId, request.DoctorId, request.StartsAt,
                TimeSpan.FromMinutes(request.DurationMinutes), ct);

            return Results.Created($"/api/appointments/{appointment.Id}", appointment);
        });

        group.MapGet("/", async (
            Guid? doctorId, Guid? patientId, AppointmentStatus? status,
            MedAgendaDbContext db, CancellationToken ct) =>
        {
            var query = db.Appointments.AsNoTracking().AsQueryable();
            if (doctorId.HasValue) query = query.Where(a => a.DoctorId == doctorId.Value);
            if (patientId.HasValue) query = query.Where(a => a.PatientId == patientId.Value);
            if (status.HasValue) query = query.Where(a => a.Status == status.Value);

            return Results.Ok(await query.OrderBy(a => a.StartsAt).ToListAsync(ct));
        });

        group.MapGet("/{id:guid}", async (Guid id, MedAgendaDbContext db, CancellationToken ct) =>
            await db.Appointments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct) is { } appointment
                ? Results.Ok(appointment)
                : Results.NotFound());

        group.MapGet("/stats", async (MedAgendaDbContext db, CancellationToken ct) =>
        {
            var scheduled = await db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Scheduled, ct);
            var completed = await db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Completed, ct);
            var cancelled = await db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Cancelled, ct);

            return Results.Ok(new { total = scheduled + completed + cancelled, scheduled, completed, cancelled });
        });

        group.MapPatch("/{id:guid}/cancel", async (Guid id, CancelAppointmentRequest request, AppointmentService service, CancellationToken ct) =>
            Results.Ok(await service.CancelAsync(id, request.Reason, ct)));

        group.MapPatch("/{id:guid}/complete", async (Guid id, AppointmentService service, CancellationToken ct) =>
            Results.Ok(await service.CompleteAsync(id, ct)));
    }
}