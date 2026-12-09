namespace MedAgenda.Api.Contracts;

public record CreatePatientRequest(string? Name, string? Email, DateOnly BirthDate);

public record CreateDoctorRequest(string? Name, string? Specialty, string? Crm);

public record ScheduleAppointmentRequest(
    Guid PatientId,
    Guid DoctorId,
    DateTimeOffset StartsAt,
    int DurationMinutes = 30);

public record CancelAppointmentRequest(string? Reason);