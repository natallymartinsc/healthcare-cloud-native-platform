namespace Healthcare.Devices.Domain.Devices;

/// <summary>
/// A device-to-patient assignment over the half-open interval [AssignedAt, UnassignedAt).
/// UnassignedAt = null means the assignment is still open (extends to infinity).
/// </summary>
public sealed class DeviceAssignment
{
    private DeviceAssignment()
    {
    }

    public Guid Id { get; private set; }

    public Guid DeviceId { get; private set; }

    public Guid PatientId { get; private set; }

    public DateTimeOffset AssignedAt { get; private set; }

    public DateTimeOffset? UnassignedAt { get; private set; }

    public bool IsOpen => UnassignedAt is null;

    /// <summary>True when <paramref name="instant"/> falls inside [AssignedAt, UnassignedAt).</summary>
    public bool Contains(DateTimeOffset instant) => instant >= AssignedAt && (UnassignedAt is null || instant < UnassignedAt);

    /// <summary>True when an interval starting at <paramref name="start"/> and never ending would overlap this one.</summary>
    internal bool OverlapsOpenIntervalStartingAt(DateTimeOffset start) => UnassignedAt is null || start < UnassignedAt;

    internal static DeviceAssignment Open(Guid deviceId, Guid patientId, DateTimeOffset assignedAt) =>
        new()
        {
            Id = Guid.CreateVersion7(assignedAt),
            DeviceId = deviceId,
            PatientId = patientId,
            AssignedAt = assignedAt,
        };

    internal void Close(DateTimeOffset unassignedAt) => UnassignedAt = unassignedAt;
}
