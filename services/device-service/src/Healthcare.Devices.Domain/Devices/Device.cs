using System.Text.RegularExpressions;
using Healthcare.Devices.Domain.Common;

namespace Healthcare.Devices.Domain.Devices;

/// <summary>
/// Device aggregate root. Owns its assignment history so the "no overlapping assignments"
/// invariant is checked in one place. The database enforces the same rule against races.
/// </summary>
public sealed partial class Device
{
    public const int MaxModelLength = 100;
    public const int MaxFirmwareLength = 50;

    /// <summary>Tolerated clock skew between client and server for client-supplied timestamps.</summary>
    public static readonly TimeSpan AllowedClockSkew = TimeSpan.FromMinutes(5);

    private readonly List<DeviceAssignment> _assignments = [];

    private Device()
    {
    }

    public Guid Id { get; private set; }

    public string SerialNumber { get; private set; } = string.Empty;

    public DeviceType Type { get; private set; }

    public string Model { get; private set; } = string.Empty;

    public string FirmwareVersion { get; private set; } = string.Empty;

    public DeviceStatus Status { get; private set; }

    public DateTimeOffset RegisteredAt { get; private set; }

    public DateTimeOffset? RetiredAt { get; private set; }

    public IReadOnlyList<SignalType> SupportedSignals => DeviceCapabilities.SupportedSignals(Type);

    public IReadOnlyList<DeviceAssignment> Assignments => _assignments;

    public DeviceAssignment? CurrentAssignment => _assignments.SingleOrDefault(a => a.IsOpen);

    public static Device Register(string? serialNumber, DeviceType? type, string? model, string? firmwareVersion, DateTimeOffset now)
    {
        var errors = new ValidationErrors();
        var serial = serialNumber?.Trim() ?? string.Empty;
        if (!SerialPattern().IsMatch(serial))
        {
            errors.Add(nameof(SerialNumber), "Must be 3-64 characters: letters, digits and hyphens.");
        }

        if (type is null || !Enum.IsDefined(type.Value))
        {
            errors.Add(nameof(Type), $"Must be one of: {string.Join(", ", Enum.GetNames<DeviceType>())}.");
        }

        var modelValue = Required(model, nameof(Model), MaxModelLength, errors);
        var firmware = Required(firmwareVersion, nameof(FirmwareVersion), MaxFirmwareLength, errors);
        errors.ThrowIfAny();

        var utcNow = now.ToUniversalTime();
        return new Device
        {
            Id = Guid.CreateVersion7(utcNow),
            SerialNumber = serial.ToUpperInvariant(),
            Type = type!.Value,
            Model = modelValue,
            FirmwareVersion = firmware,
            Status = DeviceStatus.Active,
            RegisteredAt = utcNow,
        };
    }

    public DeviceAssignment Assign(Guid patientId, DateTimeOffset? assignedAt, DateTimeOffset now)
    {
        var start = (assignedAt ?? now).ToUniversalTime();
        var errors = new ValidationErrors();
        if (patientId == Guid.Empty)
        {
            errors.Add("PatientId", "Is required.");
        }

        if (start > now + AllowedClockSkew)
        {
            errors.Add("AssignedAt", "Cannot be in the future.");
        }

        errors.ThrowIfAny();

        if (Status == DeviceStatus.Retired)
        {
            throw new DomainConflictException($"Device {SerialNumber} is retired and cannot be assigned.");
        }

        var overlapping = _assignments.FirstOrDefault(a => a.OverlapsOpenIntervalStartingAt(start));
        if (overlapping is not null)
        {
            throw new DomainConflictException(
                $"Device {SerialNumber} is already assigned to patient {overlapping.PatientId} " +
                $"from {overlapping.AssignedAt:O}{(overlapping.UnassignedAt is { } end ? $" to {end:O}" : " (open)")}.");
        }

        var assignment = DeviceAssignment.Open(Id, patientId, start);
        _assignments.Add(assignment);
        return assignment;
    }

    public DeviceAssignment EndCurrentAssignment(DateTimeOffset? unassignedAt, DateTimeOffset now)
    {
        var current = CurrentAssignment
            ?? throw new DomainConflictException($"Device {SerialNumber} has no open assignment.");
        var end = (unassignedAt ?? now).ToUniversalTime();

        var errors = new ValidationErrors();
        if (end <= current.AssignedAt)
        {
            errors.Add("UnassignedAt", "Must be after the assignment start.");
        }

        if (end > now + AllowedClockSkew)
        {
            errors.Add("UnassignedAt", "Cannot be in the future.");
        }

        errors.ThrowIfAny();
        current.Close(end);
        return current;
    }

    public void Retire(DateTimeOffset now)
    {
        if (Status == DeviceStatus.Retired)
        {
            throw new DomainConflictException($"Device {SerialNumber} is already retired.");
        }

        if (CurrentAssignment is not null)
        {
            throw new DomainConflictException($"Device {SerialNumber} is assigned to a patient. End the assignment first.");
        }

        Status = DeviceStatus.Retired;
        RetiredAt = now.ToUniversalTime();
    }

    /// <summary>FR-DEV-03: the assignment whose interval contains <paramref name="instant"/>, if any.</summary>
    public DeviceAssignment? AssignmentAt(DateTimeOffset instant) => _assignments.SingleOrDefault(a => a.Contains(instant));

    private static string Required(string? value, string field, int maxLength, ValidationErrors errors)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            errors.Add(field, "Is required.");
        }
        else if (trimmed.Length > maxLength)
        {
            errors.Add(field, $"Must be at most {maxLength} characters.");
        }

        return trimmed;
    }

    [GeneratedRegex(@"^[A-Za-z0-9-]{3,64}$", RegexOptions.CultureInvariant)]
    private static partial Regex SerialPattern();
}
