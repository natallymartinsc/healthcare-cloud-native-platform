using Healthcare.Patients.Domain.Patients;

namespace Healthcare.Patients.Api.Endpoints;

public sealed record RegisterPatientRequest(
    string? MedicalRecordNumber,
    string? GivenName,
    string? FamilyName,
    DateOnly? BirthDate,
    string? Sex);

public sealed record UpdatePatientRequest(string? GivenName, string? FamilyName, DateOnly? BirthDate, string? Sex);

public sealed record DeactivatePatientRequest(string? Reason);

public sealed record PatientResponse(
    Guid Id,
    string MedicalRecordNumber,
    string GivenName,
    string FamilyName,
    DateOnly BirthDate,
    string Sex,
    string Status,
    string? DeactivationReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static PatientResponse From(Patient p) => new(
        p.Id, p.MedicalRecordNumber, p.GivenName, p.FamilyName, p.BirthDate,
        p.Sex.ToString(), p.Status.ToString(), p.DeactivationReason, p.CreatedAt, p.UpdatedAt);
}

public sealed record PatientHistoryResponse(Guid Id, string ChangeType, DateTimeOffset OccurredAt, string Details)
{
    public static PatientHistoryResponse From(PatientHistoryEntry h) => new(h.Id, h.ChangeType.ToString(), h.OccurredAt, h.Details);
}

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
