using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Healthcare.Patients.IntegrationTests;

public class PatientApiTests(PatientApiFactory factory) : IClassFixture<PatientApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static int _mrnSeed;

    private static string NextMrn() => $"MRN-{Interlocked.Increment(ref _mrnSeed) + 10_000_000:D8}";

    private async Task<JsonElement> RegisterAsync(string mrn, string given = "Ana", string family = "Souza")
    {
        var response = await _client.PostAsJsonAsync("/api/v1/patients", new
        {
            medicalRecordNumber = mrn,
            givenName = given,
            familyName = family,
            birthDate = "1980-05-01",
            sex = "Female",
        }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Register_then_get_returns_the_patient()
    {
        var mrn = NextMrn();
        var created = await RegisterAsync(mrn);
        var id = created.GetProperty("id").GetGuid();

        var fetched = await _client.GetFromJsonAsync<JsonElement>($"/api/v1/patients/{id}", TestContext.Current.CancellationToken);

        Assert.Equal(mrn, fetched.GetProperty("medicalRecordNumber").GetString());
        Assert.Equal("Active", fetched.GetProperty("status").GetString());
    }

    [Fact]
    public async Task P1_AC_02_Invalid_input_returns_field_level_problem_details()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/patients", new
        {
            medicalRecordNumber = "bad",
            givenName = "",
            familyName = "Souza",
            birthDate = "1980-05-01",
            sex = "banana",
        }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var errors = body.GetProperty("errors");
        Assert.True(errors.TryGetProperty("MedicalRecordNumber", out _));
        Assert.True(errors.TryGetProperty("GivenName", out _));
        Assert.True(errors.TryGetProperty("Sex", out _));
    }

    [Fact]
    public async Task Duplicate_mrn_returns_409()
    {
        var mrn = NextMrn();
        await RegisterAsync(mrn);

        var response = await _client.PostAsJsonAsync("/api/v1/patients", new
        {
            medicalRecordNumber = mrn,
            givenName = "Other",
            familyName = "Person",
            birthDate = "1990-01-01",
            sex = "Male",
        }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Concurrent_registrations_with_same_mrn_produce_exactly_one_patient()
    {
        var mrn = NextMrn();
        var payload = new { medicalRecordNumber = mrn, givenName = "Ana", familyName = "Race", birthDate = "1980-05-01", sex = "Female" };

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            _client.PostAsJsonAsync("/api/v1/patients", payload, TestContext.Current.CancellationToken)));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.Created), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
    }

    [Fact]
    public async Task Update_and_deactivate_are_recorded_in_history()
    {
        var id = (await RegisterAsync(NextMrn())).GetProperty("id").GetGuid();
        var ct = TestContext.Current.CancellationToken;

        var update = await _client.PutAsJsonAsync($"/api/v1/patients/{id}",
            new { givenName = "Ana", familyName = "Lima", birthDate = "1980-05-01", sex = "Female" }, ct);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var deactivate = await _client.PostAsJsonAsync($"/api/v1/patients/{id}/deactivate", new { reason = "Transferred" }, ct);
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);
        var updateAfterDeactivate = await _client.PutAsJsonAsync($"/api/v1/patients/{id}",
            new { givenName = "X", familyName = "Y", birthDate = "1980-05-01", sex = "Female" }, ct);

        Assert.Equal(HttpStatusCode.Conflict, updateAfterDeactivate.StatusCode);
        var history = await _client.GetFromJsonAsync<JsonElement[]>($"/api/v1/patients/{id}/history", ct);
        Assert.Equal(["Registered", "DemographicsUpdated", "Deactivated"], history!.Select(h => h.GetProperty("changeType").GetString()));
    }

    [Fact]
    public async Task Search_matches_name_case_insensitively_and_treats_wildcards_literally()
    {
        var unique = $"Zy{Guid.NewGuid():N}"[..12];
        await RegisterAsync(NextMrn(), family: unique);
        var ct = TestContext.Current.CancellationToken;

        var hit = await _client.GetFromJsonAsync<JsonElement>($"/api/v1/patients?search={unique.ToUpperInvariant()}", ct);
        var wildcard = await _client.GetFromJsonAsync<JsonElement>("/api/v1/patients?search=%25%25%25", ct);

        Assert.Equal(1, hit.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, wildcard.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Unknown_patient_returns_404_and_health_is_ready()
    {
        var ct = TestContext.Current.CancellationToken;
        var missing = await _client.GetAsync($"/api/v1/patients/{Guid.NewGuid()}", ct);
        var ready = await _client.GetAsync("/health/ready", ct);

        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
    }
}
