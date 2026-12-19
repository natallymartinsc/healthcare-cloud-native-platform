using Healthcare.Patients.Application.Common;
using Healthcare.Patients.Application.Patients;
using Healthcare.Patients.Domain.Patients;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Healthcare.Patients.Infrastructure.Persistence;

internal sealed class PatientRepository(PatientDbContext db) : IPatientRepository
{
    public Task<Patient?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.Patients.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<bool> MedicalRecordNumberExistsAsync(string medicalRecordNumber, CancellationToken cancellationToken) =>
        db.Patients.AnyAsync(p => p.MedicalRecordNumber == medicalRecordNumber, cancellationToken);

    public async Task<PagedResult<Patient>> SearchAsync(string? search, PageRequest page, CancellationToken cancellationToken)
    {
        IQueryable<Patient> query = db.Patients.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{EscapeLike(search.Trim())}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.GivenName, pattern) ||
                EF.Functions.ILike(p.FamilyName, pattern) ||
                EF.Functions.ILike(p.MedicalRecordNumber, pattern));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(p => p.FamilyName).ThenBy(p => p.GivenName).ThenBy(p => p.Id)
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<Patient>(items, page.Page, page.PageSize, total);
    }

    public async Task<IReadOnlyList<PatientHistoryEntry>> GetHistoryAsync(Guid patientId, CancellationToken cancellationToken) =>
        await db.PatientHistory.AsNoTracking()
            .Where(h => h.PatientId == patientId)
            .OrderBy(h => h.OccurredAt).ThenBy(h => h.Id)
            .ToListAsync(cancellationToken);

    public void Add(Patient patient) => db.Patients.Add(patient);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConflictException("The patient was modified by another request. Reload and try again.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("A patient with the same medical record number already exists.", ex);
        }
    }

    // User input must not be able to inject LIKE wildcards.
    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
             .Replace("%", "\\%", StringComparison.Ordinal)
             .Replace("_", "\\_", StringComparison.Ordinal);
}
