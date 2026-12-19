using Healthcare.Devices.Application.Common;
using Healthcare.Devices.Domain.Devices;

namespace Healthcare.Devices.Application.Devices;

public sealed record DeviceSearch(string? Search, DeviceStatus? Status, Guid? AssignedPatientId);

public interface IDeviceRepository
{
    /// <summary>Loads the device with its full assignment history (needed to check overlaps).</summary>
    Task<Device?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> SerialNumberExistsAsync(string serialNumber, CancellationToken cancellationToken);

    Task<PagedResult<Device>> SearchAsync(DeviceSearch search, PageRequest page, CancellationToken cancellationToken);

    void Add(Device device);

    /// <summary>Persists changes. Throws <see cref="ConflictException"/> on unique, exclusion or concurrency conflicts.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
