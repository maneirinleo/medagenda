using System.Net;
using System.Net.Http.Json;
using MedAgenda.Api.Contracts;

namespace MedAgenda.IntegrationTests;

/// <summary>Testes de integração: API + EF Core + PostgreSQL reais.</summary>
public class ApiIntegrationTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public ApiIntegrationTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private record IdDto(Guid Id);
    private record AppointmentDto(Guid Id, string Status);

    // ---------- Auxiliares ----------

    private async Task<Guid> CreatePatientAsync()
    {
        var request = new CreatePatientRequest("Paciente Teste", $"{Guid.NewGuid():N}@teste.com", new DateOnly(1990, 5, 20));
        var response = await _client.PostAsJsonAsync("/api/patients", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<IdDto>())!.Id;
    }

    private async Task<Guid> CreateDoctorAsync()
    {
        var crm = ($"CRM-{Guid.NewGuid():N}")[..20];
        var request = new CreateDoctorRequest("Dra. Teste", "Cardiologia", crm);
        var response = await _client.PostAsJsonAsync("/api/doctors", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<IdDto>())!.Id;
    }

    private Task<HttpResponseMessage> ScheduleAsync(Guid patientId, Guid doctorId, DateTimeOffset startsAt) =>
        _client.PostAsJsonAsync("/api/appointments", new ScheduleAppointmentRequest(patientId, doctorId, startsAt, 30));

    /// <summary>Próximo dia útil (a partir de 2 dias à frente), às 10:00 UTC.</summary>
    private static DateTimeOffset NextBusinessDayAt10()
    {
        var date = DateTime.UtcNow.Date.AddDays(2);
        while (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            date = date.AddDays(1);
        return new DateTimeOffset(date.AddHours(10), TimeSpan.Zero);
    }

    private static DateTimeOffset NextSaturdayAt10()
    {
        var date = DateTime.UtcNow.Date.AddDays(1);
        while (date.DayOfWeek != DayOfWeek.Saturday)
            date = date.AddDays(1);
        return new DateTimeOffset(date.AddHours(10), TimeSpan.Zero);
    }

    // ---------- Testes ----------

    [Fact]
    public async Task Stats_ReturnsAppointmentCounters()
    {
        var response = await _client.GetAsync("/api/appointments/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("scheduled", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Health_WithDatabaseUp_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
    [Fact]
    public async Task Version_ReturnsApplicationName()
    {
        var response = await _client.GetAsync("/version");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("MedAgenda API", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreatePatient_WithValidData_ReturnsCreated()
    {
        var request = new CreatePatientRequest("Maria Silva", $"{Guid.NewGuid():N}@teste.com", new DateOnly(1985, 3, 10));

        var response = await _client.PostAsJsonAsync("/api/patients", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task CreatePatient_WithDuplicateEmail_ReturnsConflict()
    {
        var request = new CreatePatientRequest("Maria Silva", $"{Guid.NewGuid():N}@teste.com", new DateOnly(1985, 3, 10));
        await _client.PostAsJsonAsync("/api/patients", request);

        var second = await _client.PostAsJsonAsync("/api/patients", request);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task CreateDoctor_WithoutName_ReturnsUnprocessableEntity()
    {
        var request = new CreateDoctorRequest("", "Cardiologia", "CRM-SEM-NOME");

        var response = await _client.PostAsJsonAsync("/api/doctors", request);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Schedule_WithValidData_ReturnsCreated()
    {
        var patientId = await CreatePatientAsync();
        var doctorId = await CreateDoctorAsync();

        var response = await ScheduleAsync(patientId, doctorId, NextBusinessDayAt10());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var appointment = await response.Content.ReadFromJsonAsync<AppointmentDto>();
        Assert.Equal("Scheduled", appointment!.Status);
    }

    [Fact]
    public async Task Schedule_SameDoctorSameTime_ReturnsConflict()
    {
        var doctorId = await CreateDoctorAsync();
        var startsAt = NextBusinessDayAt10();
        await ScheduleAsync(await CreatePatientAsync(), doctorId, startsAt);

        var second = await ScheduleAsync(await CreatePatientAsync(), doctorId, startsAt);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Schedule_OnWeekend_ReturnsUnprocessableEntity()
    {
        var patientId = await CreatePatientAsync();
        var doctorId = await CreateDoctorAsync();

        var response = await ScheduleAsync(patientId, doctorId, NextSaturdayAt10());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Schedule_WithUnknownPatient_ReturnsNotFound()
    {
        var doctorId = await CreateDoctorAsync();

        var response = await ScheduleAsync(Guid.NewGuid(), doctorId, NextBusinessDayAt10());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cancel_ScheduledAppointment_ChangesStatusToCancelled()
    {
        var created = await ScheduleAsync(await CreatePatientAsync(), await CreateDoctorAsync(), NextBusinessDayAt10());
        var appointment = await created.Content.ReadFromJsonAsync<AppointmentDto>();

        var cancelRequest = new HttpRequestMessage(HttpMethod.Patch, $"/api/appointments/{appointment!.Id}/cancel")
        {
            Content = JsonContent.Create(new CancelAppointmentRequest("Imprevisto"))
        };
        var response = await _client.SendAsync(cancelRequest);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cancelled = await response.Content.ReadFromJsonAsync<AppointmentDto>();
        Assert.Equal("Cancelled", cancelled!.Status);
    }
}