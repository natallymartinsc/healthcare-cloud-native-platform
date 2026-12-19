using Healthcare.Patients.Application.Common;
using Healthcare.Patients.Domain.Patients;

namespace Healthcare.Patients.Application.Patients;

/// <summary>Use cases for patient administration. Orchestrates the domain and the repository; holds no business rules itself.</summary>
public sealed class PatientManagement(IPatientRepository repository, TimeProvider timeProvider)
{
    public async Task<Patient> RegisterAsync(RegisterPatientCommand command, CancellationToken cancellationToken)
    {
        var patient = Patient.Register(
            command.MedicalRecordNumber,
            command.GivenName,
            command.FamilyName,
            command.BirthDate,
            command.Sex,
            timeProvider.GetUtcNow());

        // Fast, friendly check. The unique index is the real guarantee under concurrency.
        if (await repository.MedicalRecordNumberExistsAsync(patient.MedicalRecordNumber, cancellationToken))
        {
            throw new ConflictException($"A patient with medical record number {patient.MedicalRecordNumber} already exists.");
        }

        repository.Add(patient);
        await repository.SaveChangesAsync(cancellationToken);
        return patient;
    }

    public async Task<Patient> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await repository.GetAsync(id, cancellationToken) ?? throw new NotFoundException($"Patient {id} was not found.");

    public Task<PagedResult<Patient>> SearchAsync(string? search, PageRequest page, CancellationToken cancellationToken) =>
        repository.SearchAsync(search, page, cancellationToken);

    public async Task<Patient> UpdateAsync(UpdatePatientCommand command, CancellationToken cancellationToken)
    {
        var patient = await GetAsync(command.PatientId, cancellationToken);
        patient.UpdateDemographics(command.GivenName, command.FamilyName, command.BirthDate, command.Sex, timeProvider.GetUtcNow());
        await repository.SaveChangesAsync(cancellationToken);
        return patient;
    }

    public async Task<Patient> DeactivateAsync(Guid id, string? reason, CancellationToken cancellationToken)
    {
        var patient = await GetAsync(id, cancellationToken);
        patient.Deactivate(reason, timeProvider.GetUtcNow());
        await repository.SaveChangesAsync(cancellationToken);
        return patient;
    }

    public async Task<IReadOnlyList<PatientHistoryEntry>> GetHistoryAsync(Guid id, CancellationToken cancellationToken)
    {
        _ = await GetAsync(id, cancellationToken);
        return await repository.GetHistoryAsync(id, cancellationToken);
    }
}
