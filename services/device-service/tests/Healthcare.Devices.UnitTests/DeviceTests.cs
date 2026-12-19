using Healthcare.Devices.Domain.Common;
using Healthcare.Devices.Domain.Devices;

namespace Healthcare.Devices.UnitTests;

public class DeviceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid PatientA = Guid.Parse("0193f000-0000-7000-8000-00000000000a");
    private static readonly Guid PatientB = Guid.Parse("0193f000-0000-7000-8000-00000000000b");

    private static Device NewDevice() => Device.Register("sn-001", DeviceType.PulseOximeter, "OxiSim 2", "1.4.0", Now.AddDays(-30));

    [Fact]
    public void FR_DEV_01_Register_normalizes_serial_and_derives_signals_from_type()
    {
        var device = NewDevice();

        Assert.Equal("SN-001", device.SerialNumber);
        Assert.Equal([SignalType.HeartRate, SignalType.OxygenSaturation], device.SupportedSignals);
        Assert.Equal(DeviceStatus.Active, device.Status);
    }

    [Fact]
    public void Register_reports_all_invalid_fields()
    {
        var ex = Assert.Throws<DomainValidationException>(() => Device.Register("a", (DeviceType)99, " ", null, Now));

        Assert.Equal(["FirmwareVersion", "Model", "SerialNumber", "Type"], ex.Errors.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AC_03_Assign_rejects_overlap_with_open_assignment()
    {
        var device = NewDevice();
        device.Assign(PatientA, Now.AddHours(-5), Now);

        var ex = Assert.Throws<DomainConflictException>(() => device.Assign(PatientB, Now.AddHours(-1), Now));
        Assert.Contains(PatientA.ToString(), ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AC_03_Assign_rejects_backdated_start_inside_a_closed_interval()
    {
        var device = NewDevice();
        device.Assign(PatientA, Now.AddHours(-5), Now);
        device.EndCurrentAssignment(Now.AddHours(-2), Now);

        Assert.Throws<DomainConflictException>(() => device.Assign(PatientB, Now.AddHours(-3), Now));
    }

    [Fact]
    public void Assign_starting_exactly_when_previous_ended_is_allowed_because_intervals_are_half_open()
    {
        var device = NewDevice();
        device.Assign(PatientA, Now.AddHours(-5), Now);
        device.EndCurrentAssignment(Now.AddHours(-2), Now);

        var next = device.Assign(PatientB, Now.AddHours(-2), Now);

        Assert.Equal(PatientB, device.CurrentAssignment?.PatientId);
        Assert.Equal(Now.AddHours(-2), next.AssignedAt);
    }

    [Fact]
    public void FR_DEV_03_AssignmentAt_returns_interval_containing_instant()
    {
        var device = NewDevice();
        device.Assign(PatientA, Now.AddHours(-5), Now);
        device.EndCurrentAssignment(Now.AddHours(-2), Now);
        device.Assign(PatientB, Now.AddHours(-1), Now);

        Assert.Equal(PatientA, device.AssignmentAt(Now.AddHours(-3))?.PatientId);
        Assert.Null(device.AssignmentAt(Now.AddHours(-2)));       // end is exclusive
        Assert.Null(device.AssignmentAt(Now.AddMinutes(-90)));   // gap between assignments
        Assert.Equal(PatientB, device.AssignmentAt(Now)?.PatientId);
        Assert.Null(device.AssignmentAt(Now.AddHours(-6)));
    }

    [Fact]
    public void Assign_validates_patient_and_future_start()
    {
        var device = NewDevice();

        var ex = Assert.Throws<DomainValidationException>(() => device.Assign(Guid.Empty, Now.AddHours(1), Now));

        Assert.Equal(["AssignedAt", "PatientId"], ex.Errors.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void End_must_be_after_start_and_requires_open_assignment()
    {
        var device = NewDevice();
        Assert.Throws<DomainConflictException>(() => device.EndCurrentAssignment(Now, Now));

        device.Assign(PatientA, Now.AddHours(-1), Now);
        Assert.Throws<DomainValidationException>(() => device.EndCurrentAssignment(Now.AddHours(-1), Now));
    }

    [Fact]
    public void Retire_requires_no_open_assignment_and_blocks_new_assignments()
    {
        var device = NewDevice();
        device.Assign(PatientA, Now.AddHours(-1), Now);
        Assert.Throws<DomainConflictException>(() => device.Retire(Now));

        device.EndCurrentAssignment(Now, Now);
        device.Retire(Now);

        Assert.Equal(DeviceStatus.Retired, device.Status);
        Assert.Throws<DomainConflictException>(() => device.Assign(PatientB, Now, Now));
    }
}
