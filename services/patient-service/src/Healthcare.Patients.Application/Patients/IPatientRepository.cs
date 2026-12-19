using Healthcare.Patients.Application.Common;
using Healthcare.Patients.Domain.Patients;

namespace Healthcare.Patients.Application.Patients;

/// <summary>Persistence port. Implemented in Infrastructure so the application layer does not depend on EF Core.</summary>
public interface IPatientRepository
{
    Task<Patient?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> MedicalRecordNumberExistsAsync(string medicalRecordNumber, CancellationToken cancellationToken);

    Task<PagedResult<Patient>> SearchAsync(string? search, PageRequest page, CancellationToken cancellationToken);

    Task<IReadOnlyList<PatientHistoryEntry>> GetHistoryAsync(Guid patientId, CancellationToken cancellationToken);

    void Add(Patient patient);

    /// <summary>Persists changes. Throws <see cref="ConflictException"/> on unique-key or concurrency conflicts.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
