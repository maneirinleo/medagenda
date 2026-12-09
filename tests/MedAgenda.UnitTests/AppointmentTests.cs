using MedAgenda.Domain;

namespace MedAgenda.UnitTests;

public class AppointmentTests
{
    // Relógio fixo: segunda-feira, 02/03/2026, 09:00 UTC
    private static readonly DateTimeOffset Now = new(2026, 3, 2, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid PatientId = Guid.NewGuid();
    private static readonly Guid DoctorId = Guid.NewGuid();
    private static readonly TimeSpan Thirty = TimeSpan.FromMinutes(30);

    private static DateTimeOffset At(int day, int hour, int minute = 0) =>
        new(2026, 3, day, hour, minute, 0, TimeSpan.Zero); // dia 3 = terça, dia 7 = sábado

    private static Appointment ScheduledOn(int day, int hour) =>
        Appointment.Schedule(PatientId, DoctorId, At(day, hour), Thirty, Now);

    [Fact]
    public void Schedule_WithValidData_CreatesScheduledAppointment()
    {
        var appointment = ScheduledOn(day: 3, hour: 10);

        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
        Assert.Equal(At(3, 10, 30), appointment.EndsAt);
    }

    [Fact]
    public void Schedule_InThePast_ThrowsDomainException()
    {
        var past = Now.AddHours(-1);

        Assert.Throws<DomainException>(() =>
            Appointment.Schedule(PatientId, DoctorId, past, Thirty, Now));
    }

    [Fact]
    public void Schedule_OnWeekend_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => ScheduledOn(day: 7, hour: 10));
    }

    [Theory]
    [InlineData(7, 30)]   // antes da abertura
    [InlineData(17, 45)]  // começa dentro do horário, mas termina às 18:15
    public void Schedule_OutsideWorkingHours_ThrowsDomainException(int hour, int minute)
    {
        Assert.Throws<DomainException>(() =>
            Appointment.Schedule(PatientId, DoctorId, At(3, hour, minute), Thirty, Now));
    }

    [Fact]
    public void Cancel_WithLessThanTwoHoursNotice_ThrowsDomainException()
    {
        var appointment = ScheduledOn(day: 3, hour: 10);
        var tooLate = At(3, 9); // 1h antes

        Assert.Throws<DomainException>(() => appointment.Cancel("Imprevisto", tooLate));
    }

    [Fact]
    public void OverlapsWith_OverlappingAppointments_ReturnsTrue()
    {
        var first = ScheduledOn(day: 3, hour: 10);
        var second = Appointment.Schedule(PatientId, DoctorId, At(3, 10, 15), Thirty, Now);

        Assert.True(first.OverlapsWith(second));
    }

    // ---------- Testes escritos por você (etapa 1.5) ----------

    [Fact]
    public void Cancel_WithEnoughNotice_MarksAsCancelled()
    {
        // Arrange: consulta na terça às 10:00; "agora" será terça às 07:00 (3h antes)
        var appointment = ScheduledOn(day: 3, hour: 10);
        var threeHoursBefore = At(3, 7);

        // Act
        appointment.Cancel("Paciente viajou", threeHoursBefore);

        // Assert
        Assert.Equal(AppointmentStatus.Cancelled, appointment.Status);
        Assert.Equal("Paciente viajou", appointment.CancellationReason);
    }

    [Fact]
    public void Complete_BeforeStart_ThrowsDomainException()
    {
        // Arrange: consulta às 10:00; "agora" é 09:00, antes do início
        var appointment = ScheduledOn(day: 3, hour: 10);
        var beforeStart = At(3, 9);

        // Act + Assert
        Assert.Throws<DomainException>(() => appointment.Complete(beforeStart));
    }

    [Fact]
    public void OverlapsWith_BackToBackAppointments_ReturnsFalse()
    {
        // Arrange: a primeira vai das 10:00 às 10:30; a segunda começa exatamente às 10:30
        var first = ScheduledOn(day: 3, hour: 10);
        var second = Appointment.Schedule(PatientId, DoctorId, At(3, 10, 30), Thirty, Now);

        // Act + Assert
        Assert.False(first.OverlapsWith(second));
    }
}