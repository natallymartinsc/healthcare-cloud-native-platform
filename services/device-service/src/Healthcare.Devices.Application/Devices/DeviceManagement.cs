using Healthcare.Devices.Application.Common;
using Healthcare.Devices.Domain.Devices;

namespace Healthcare.Devices.Application.Devices;

public sealed record RegisterDeviceCommand(string? SerialNumber, DeviceType? Type, string? Model, string? FirmwareVersion);

/// <summary>Use cases for the device registry and device-to-patient assignments.</summary>
public sealed class DeviceManagement(IDeviceRepository repository, TimeProvider timeProvider)
{
    public async Task<Device> RegisterAsync(RegisterDeviceCommand command, CancellationToken cancellationToken)
    {
        var device = Device.Register(command.SerialNumber, command.Type, command.Model, command.FirmwareVersion, timeProvider.GetUtcNow());
        if (await repository.SerialNumberExistsAsync(device.SerialNumber, cancellationToken))
        {
            throw new ConflictException($"A device with serial number {device.SerialNumber} already exists.");
        }

        repository.Add(device);
        await repository.SaveChangesAsync(cancellationToken);
        return device;
    }

    public async Task<Device> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await repository.GetAsync(id, cancellationToken) ?? throw new NotFoundException($"Device {id} was not found.");

    public Task<PagedResult<Device>> SearchAsync(DeviceSearch search, PageRequest page, CancellationToken cancellationToken) =>
        repository.SearchAsync(search, page, cancellationToken);

    public async Task<DeviceAssignment> AssignAsync(Guid deviceId, Guid patientId, DateTimeOffset? assignedAt, CancellationToken cancellationToken)
    {
        // Phase 1 limitation: the patient's existence is not verified here (no patient data in this
        // service yet). Phase 3 adds a local projection fed by patient events (ADR-0006/0007).
        var device = await GetAsync(deviceId, cancellationToken);
        var assignment = device.Assign(patientId, assignedAt, timeProvider.GetUtcNow());
        await repository.SaveChangesAsync(cancellationToken);
        return assignment;
    }

    public async Task<DeviceAssignment> EndCurrentAssignmentAsync(Guid deviceId, DateTimeOffset? unassignedAt, CancellationToken cancellationToken)
    {
        var device = await GetAsync(deviceId, cancellationToken);
        var assignment = device.EndCurrentAssignment(unassignedAt, timeProvider.GetUtcNow());
        await repository.SaveChangesAsync(cancellationToken);
        return assignment;
    }

    public async Task<Device> RetireAsync(Guid deviceId, CancellationToken cancellationToken)
    {
        var device = await GetAsync(deviceId, cancellationToken);
        device.Retire(timeProvider.GetUtcNow());
        await repository.SaveChangesAsync(cancellationToken);
        return device;
    }

    public async Task<DeviceAssignment> GetAssignmentAtAsync(Guid deviceId, DateTimeOffset instant, CancellationToken cancellationToken)
    {
        var device = await GetAsync(deviceId, cancellationToken);
        return device.AssignmentAt(instant.ToUniversalTime())
            ?? throw new NotFoundException($"Device {deviceId} was not assigned to any patient at {instant:O}.");
    }
}
