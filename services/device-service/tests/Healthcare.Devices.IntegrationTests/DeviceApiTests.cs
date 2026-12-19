using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Healthcare.Devices.IntegrationTests;

public class DeviceApiTests(DeviceApiFactory factory) : IClassFixture<DeviceApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Guid> RegisterDeviceAsync(string type = "VitalSignsMonitor")
    {
        var response = await _client.PostAsJsonAsync("/api/v1/devices", new
        {
            serialNumber = $"SN-{Guid.NewGuid():N}"[..20],
            type,
            model = "SimMonitor X",
            firmwareVersion = "2.0.1",
        }, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task Register_returns_supported_signals_for_type()
    {
        var id = await RegisterDeviceAsync("PulseOximeter");

        var device = await _client.GetFromJsonAsync<JsonElement>($"/api/v1/devices/{id}", Ct);

        Assert.Equal(["HeartRate", "OxygenSaturation"], device.GetProperty("supportedSignals").EnumerateArray().Select(s => s.GetString()));
    }

    [Fact]
    public async Task Duplicate_serial_number_is_case_insensitive_conflict()
    {
        var payload = new { serialNumber = "dup-serial-1", type = "Thermometer", model = "T1", firmwareVersion = "1" };
        Assert.Equal(HttpStatusCode.Created, (await _client.PostAsJsonAsync("/api/v1/devices", payload, Ct)).StatusCode);

        var second = await _client.PostAsJsonAsync("/api/v1/devices", payload with { serialNumber = "DUP-SERIAL-1" }, Ct);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task P1_AC_03_Overlapping_assignment_returns_409()
    {
        var id = await RegisterDeviceAsync();
        var first = await _client.PostAsJsonAsync($"/api/v1/devices/{id}/assignments", new { patientId = Guid.NewGuid() }, Ct);
        var second = await _client.PostAsJsonAsync($"/api/v1/devices/{id}/assignments", new { patientId = Guid.NewGuid() }, Ct);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task P1_AC_03_Concurrent_assignments_are_serialized_by_the_database()
    {
        // Each request loads the device before any of them commits, so all pass the in-memory check.
        // Only the PostgreSQL exclusion constraint can guarantee a single winner.
        var id = await RegisterDeviceAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            _client.PostAsJsonAsync($"/api/v1/devices/{id}/assignments", new { patientId = Guid.NewGuid() }, Ct)));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.Created), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        var history = await _client.GetFromJsonAsync<JsonElement[]>($"/api/v1/devices/{id}/assignments", Ct);
        Assert.Single(history!);
    }

    [Fact]
    public async Task P1_AC_04_Lookup_at_time_returns_matching_assignment_or_404()
    {
        var id = await RegisterDeviceAsync();
        var patient = Guid.NewGuid();
        var start = DateTimeOffset.UtcNow.AddHours(-3);
        var end = DateTimeOffset.UtcNow.AddHours(-1);
        await _client.PostAsJsonAsync($"/api/v1/devices/{id}/assignments", new { patientId = patient, assignedAt = start }, Ct);
        var ended = await _client.PostAsJsonAsync($"/api/v1/devices/{id}/assignments/current/end", new { unassignedAt = end }, Ct);
        Assert.Equal(HttpStatusCode.OK, ended.StatusCode);

        var inside = await _client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/devices/{id}/assignments?at={Uri.EscapeDataString(start.AddHours(1).ToString("O"))}", Ct);
        var after = await _client.GetAsync($"/api/v1/devices/{id}/assignments?at={Uri.EscapeDataString(end.ToString("O"))}", Ct);

        Assert.Equal(patient, inside.GetProperty("patientId").GetGuid());
        Assert.Equal(HttpStatusCode.NotFound, after.StatusCode);
    }

    [Fact]
    public async Task Filter_by_patient_returns_currently_assigned_devices_only()
    {
        var patient = Guid.NewGuid();
        var assigned = await RegisterDeviceAsync();
        var released = await RegisterDeviceAsync();
        await _client.PostAsJsonAsync($"/api/v1/devices/{assigned}/assignments", new { patientId = patient }, Ct);
        await _client.PostAsJsonAsync($"/api/v1/devices/{released}/assignments", new { patientId = patient, assignedAt = DateTimeOffset.UtcNow.AddHours(-2) }, Ct);
        await _client.PostAsJsonAsync($"/api/v1/devices/{released}/assignments/current/end", new { }, Ct);

        var page = await _client.GetFromJsonAsync<JsonElement>($"/api/v1/devices?patientId={patient}", Ct);

        var ids = page.GetProperty("items").EnumerateArray().Select(d => d.GetProperty("id").GetGuid()).ToList();
        Assert.Equal([assigned], ids);
    }

    [Fact]
    public async Task Invalid_input_returns_400_with_field_errors()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/devices", new { serialNumber = "x", type = "Toaster", model = "", firmwareVersion = "1" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("errors");
        Assert.True(errors.TryGetProperty("SerialNumber", out _));
        Assert.True(errors.TryGetProperty("Type", out _));
        Assert.True(errors.TryGetProperty("Model", out _));
    }
}
