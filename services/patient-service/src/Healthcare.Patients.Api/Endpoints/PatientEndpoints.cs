using Healthcare.Patients.Application.Common;
using Healthcare.Patients.Application.Patients;
using Healthcare.Patients.Domain.Patients;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Healthcare.Patients.Api.Endpoints;

public static class PatientEndpoints
{
    public static IEndpointRouteBuilder MapPatientEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/patients").WithTags("Patients");

        group.MapPost("/", async Task<Created<PatientResponse>> (RegisterPatientRequest request, PatientManagement patients, CancellationToken ct) =>
        {
            var patient = await patients.RegisterAsync(
                new RegisterPatientCommand(request.MedicalRecordNumber, request.GivenName, request.FamilyName, request.BirthDate, ParseSex(request.Sex)),
                ct);
            return TypedResults.Created($"/api/v1/patients/{patient.Id}", PatientResponse.From(patient));
        });

        group.MapGet("/", async Task<Ok<PagedResponse<PatientResponse>>> (string? search, int? page, int? pageSize, PatientManagement patients, CancellationToken ct) =>
        {
            var result = await patients.SearchAsync(search, new PageRequest(page, pageSize), ct);
            return TypedResults.Ok(new PagedResponse<PatientResponse>(
                result.Items.Select(PatientResponse.From).ToList(), result.Page, result.PageSize, result.TotalCount));
        });

        group.MapGet("/{id:guid}", async Task<Ok<PatientResponse>> (Guid id, PatientManagement patients, CancellationToken ct) =>
            TypedResults.Ok(PatientResponse.From(await patients.GetAsync(id, ct))));

        group.MapPut("/{id:guid}", async Task<Ok<PatientResponse>> (Guid id, UpdatePatientRequest request, PatientManagement patients, CancellationToken ct) =>
        {
            var patient = await patients.UpdateAsync(
                new UpdatePatientCommand(id, request.GivenName, request.FamilyName, request.BirthDate, ParseSex(request.Sex)), ct);
            return TypedResults.Ok(PatientResponse.From(patient));
        });

        group.MapPost("/{id:guid}/deactivate", async Task<Ok<PatientResponse>> (Guid id, DeactivatePatientRequest? request, PatientManagement patients, CancellationToken ct) =>
            TypedResults.Ok(PatientResponse.From(await patients.DeactivateAsync(id, request?.Reason, ct))));

        group.MapGet("/{id:guid}/history", async Task<Ok<List<PatientHistoryResponse>>> (Guid id, PatientManagement patients, CancellationToken ct) =>
            TypedResults.Ok((await patients.GetHistoryAsync(id, ct)).Select(PatientHistoryResponse.From).ToList()));

        return app;
    }

    // Unknown or numeric values become null so the domain reports a field-level validation error.
    private static Sex? ParseSex(string? value) =>
        !string.IsNullOrWhiteSpace(value) && !int.TryParse(value, out _) && Enum.TryParse<Sex>(value, ignoreCase: true, out var sex)
            ? sex
            : null;
}
