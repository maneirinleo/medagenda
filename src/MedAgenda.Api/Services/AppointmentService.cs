using MedAgenda.Domain;
using MedAgenda.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace MedAgenda.Api.Services;

public class AppointmentService(MedAgendaDbContext db, TimeProvider time, ILogger<AppointmentService> logger)
{
    public async Task<Appointment> ScheduleAsync(
        Guid patientId, Guid doctorId, DateTimeOffset startsAt, TimeSpan duration, CancellationToken ct)
    {
        if (!await db.Patients.AnyAsync(p => p.Id == patientId, ct))
            throw new NotFoundException("Paciente não encontrado.");
        if (!await db.Doctors.AnyAsync(d => d.Id == doctorId, ct))
            throw new NotFoundException("Médico não encontrado.");

        // Valida as regras de negócio (R1, R2, R3) no domínio
        var appointment = Appointment.Schedule(patientId, doctorId, startsAt, duration, time.GetUtcNow());

        // Regra R4: busca consultas próximas e usa a regra de sobreposição do domínio
        var windowStart = appointment.StartsAt - Appointment.MaxDuration;
        var windowEnd = appointment.EndsAt;

        var candidates = await db.Appointments
            .Where(a => a.Status == AppointmentStatus.Scheduled
                        && (a.DoctorId == doctorId || a.PatientId == patientId)
                        && a.StartsAt > windowStart
                        && a.StartsAt < windowEnd)
            .ToListAsync(ct);

        if (candidates.Any(c => c.DoctorId == doctorId && c.OverlapsWith(appointment)))
            throw new ConflictException("O médico já possui uma consulta nesse horário.");
        if (candidates.Any(c => c.PatientId == patientId && c.OverlapsWith(appointment)))
            throw new ConflictException("O paciente já possui uma consulta nesse horário.");

        db.Appointments.Add(appointment);
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Consulta {AppointmentId} agendada para {StartsAt} (médico {DoctorId}, paciente {PatientId})",
            appointment.Id, appointment.StartsAt, doctorId, patientId);

        return appointment;
    }

    public async Task<Appointment> CancelAsync(Guid id, string? reason, CancellationToken ct)
    {
        var appointment = await GetOrThrowAsync(id, ct);
        appointment.Cancel(reason ?? string.Empty, time.GetUtcNow());
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Consulta {AppointmentId} cancelada", id);
        return appointment;
    }

    public async Task<Appointment> CompleteAsync(Guid id, CancellationToken ct)
    {
        var appointment = await GetOrThrowAsync(id, ct);
        appointment.Complete(time.GetUtcNow());
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Consulta {AppointmentId} concluída", id);
        return appointment;
    }

    private async Task<Appointment> GetOrThrowAsync(Guid id, CancellationToken ct) =>
        await db.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct)
        ?? throw new NotFoundException("Consulta não encontrada.");
}