namespace MedAgenda.Domain;

public enum AppointmentStatus
{
    Scheduled = 1,
    Completed = 2,
    Cancelled = 3
}

public class Appointment
{
    public static readonly TimeSpan OpeningTime = TimeSpan.FromHours(8);
    public static readonly TimeSpan ClosingTime = TimeSpan.FromHours(18);
    public static readonly TimeSpan MinDuration = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(2);
    public static readonly TimeSpan MinCancellationNotice = TimeSpan.FromMinutes(30);

    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid DoctorId { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public TimeSpan Duration { get; private set; }
    public AppointmentStatus Status { get; private set; }
    public string? CancellationReason { get; private set; }

    public DateTimeOffset EndsAt => StartsAt + Duration;

    private Appointment() { } // exigido pelo EF Core (etapa 2)

    public static Appointment Schedule(
        Guid patientId, Guid doctorId, DateTimeOffset startsAt, TimeSpan duration, DateTimeOffset now)
    {
        if (patientId == Guid.Empty) throw new DomainException("O paciente é obrigatório.");
        if (doctorId == Guid.Empty) throw new DomainException("O médico é obrigatório.");

        if (startsAt <= now)
            throw new DomainException("Não é possível agendar uma consulta no passado.");

        if (duration < MinDuration || duration > MaxDuration)
            throw new DomainException("A duração deve ficar entre 15 minutos e 2 horas.");

        if (startsAt.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            throw new DomainException("Não há atendimento aos finais de semana.");

        if (startsAt.TimeOfDay < OpeningTime || startsAt.TimeOfDay + duration > ClosingTime)
            throw new DomainException("A consulta deve ocorrer entre 08:00 e 18:00.");

        return new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = patientId,
            DoctorId = doctorId,
            StartsAt = startsAt.ToUniversalTime(),
            Duration = duration,
            Status = AppointmentStatus.Scheduled
        };
    }

    public bool OverlapsWith(Appointment other) =>
        Status == AppointmentStatus.Scheduled
        && other.Status == AppointmentStatus.Scheduled
        && StartsAt < other.EndsAt
        && other.StartsAt < EndsAt;

    public void Cancel(string reason, DateTimeOffset now)
    {
        if (Status != AppointmentStatus.Scheduled)
            throw new DomainException("Apenas consultas agendadas podem ser canceladas.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("O motivo do cancelamento é obrigatório.");

        if (StartsAt - now < MinCancellationNotice)
            throw new DomainException("O cancelamento exige antecedência mínima de 2 horas.");

        Status = AppointmentStatus.Cancelled;
        CancellationReason = reason.Trim();
    }

    public void Complete(DateTimeOffset now)
    {
        if (Status != AppointmentStatus.Scheduled)
            throw new DomainException("Apenas consultas agendadas podem ser concluídas.");

        if (now < StartsAt)
            throw new DomainException("A consulta ainda não ocorreu.");

        Status = AppointmentStatus.Completed;
    }
}