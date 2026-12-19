namespace Healthcare.Devices.Domain.Devices;

public enum DeviceType
{
    VitalSignsMonitor = 0,
    PulseOximeter = 1,
    EcgMonitor = 2,
    Thermometer = 3,
    BloodPressureMonitor = 4,
}

public enum DeviceStatus
{
    Active = 0,
    Retired = 1,
}

public enum SignalType
{
    HeartRate = 0,
    BloodPressure = 1,
    OxygenSaturation = 2,
    BodyTemperature = 3,
    Ecg = 4,
}

public static class DeviceCapabilities
{
    private static readonly Dictionary<DeviceType, SignalType[]> Signals = new()
    {
        [DeviceType.VitalSignsMonitor] = [SignalType.HeartRate, SignalType.BloodPressure, SignalType.OxygenSaturation, SignalType.BodyTemperature],
        [DeviceType.PulseOximeter] = [SignalType.HeartRate, SignalType.OxygenSaturation],
        [DeviceType.EcgMonitor] = [SignalType.Ecg, SignalType.HeartRate],
        [DeviceType.Thermometer] = [SignalType.BodyTemperature],
        [DeviceType.BloodPressureMonitor] = [SignalType.BloodPressure, SignalType.HeartRate],
    };

    public static IReadOnlyList<SignalType> SupportedSignals(DeviceType type) => Signals[type];
}
