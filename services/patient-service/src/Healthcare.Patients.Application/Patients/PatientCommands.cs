using Healthcare.Patients.Domain.Patients;

namespace Healthcare.Patients.Application.Patients;

public sealed record RegisterPatientCommand(
    string? MedicalRecordNumber,
    string? GivenName,
    string? FamilyName,
    DateOnly? BirthDate,
    Sex? Sex);

public sealed record UpdatePatientCommand(Guid PatientId, string? GivenName, string? FamilyName, DateOnly? BirthDate, Sex? Sex);
