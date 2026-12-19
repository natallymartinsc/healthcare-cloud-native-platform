using Healthcare.Devices.Application.Common;
using Healthcare.Devices.Application.Devices;
using Healthcare.Devices.Domain.Devices;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Healthcare.Devices.Infrastructure.Persistence;

internal sealed class DeviceRepository(DeviceDbContext db) : IDeviceRepository
{
    public Task<Device?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.Devices.Include(d => d.Assignments).SingleOrDefaultAsync(d => d.Id == id, cancellationToken);

    public Task<bool> SerialNumberExistsAsync(string serialNumber, CancellationToken cancellationToken) =>
        db.Devices.AnyAsync(d => d.SerialNumber == serialNumber, cancellationToken);

    public async Task<PagedResult<Device>> SearchAsync(DeviceSearch search, PageRequest page, CancellationToken cancellationToken)
    {
        IQueryable<Device> query = db.Devices.AsNoTracking().Include(d => d.Assignments.Where(a => a.UnassignedAt == null));
        if (!string.IsNullOrWhiteSpace(search.Search))
        {
            var pattern = $"%{EscapeLike(search.Search.Trim())}%";
            query = query.Where(d => EF.Functions.ILike(d.SerialNumber, pattern) || EF.Functions.ILike(d.Model, pattern));
        }

        if (search.Status is { } status)
        {
            query = query.Where(d => d.Status == status);
        }

        if (search.AssignedPatientId is { } patientId)
        {
            query = query.Where(d => d.Assignments.Any(a => a.PatientId == patientId && a.UnassignedAt == null));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(d => d.SerialNumber)
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<Device>(items, page.Page, page.PageSize, total);
    }

    public void Add(Device device) => db.Devices.Add(device);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConflictException("The device was modified by another request. Reload and try again.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("A device with the same serial number already exists.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ExclusionViolation })
        {
            // Two concurrent requests both passed the in-memory overlap check; the database caught it.
            throw new ConflictException("The device already has an overlapping assignment.", ex);
        }
    }

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
             .Replace("%", "\\%", StringComparison.Ordinal)
             .Replace("_", "\\_", StringComparison.Ordinal);
}
