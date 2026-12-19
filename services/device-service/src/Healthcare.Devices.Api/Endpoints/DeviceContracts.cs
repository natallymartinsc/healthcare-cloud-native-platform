using Healthcare.Devices.Domain.Devices;

namespace Healthcare.Devices.Api.Endpoints;

public sealed record RegisterDeviceRequest(string? SerialNumber, string? Type, string? Model, string? FirmwareVersion);

public sealed record AssignDeviceRequest(Guid PatientId, DateTimeOffset? AssignedAt);

public sealed record EndAssignmentRequest(DateTimeOffset? UnassignedAt);

public sealed record AssignmentResponse(Guid Id, Guid DeviceId, Guid PatientId, DateTimeOffset AssignedAt, DateTimeOffset? UnassignedAt)
{
    public static AssignmentResponse From(DeviceAssignment a) => new(a.Id, a.DeviceId, a.PatientId, a.AssignedAt, a.UnassignedAt);
}

public sealed record DeviceResponse(
    Guid Id,
    string SerialNumber,
    string Type,
    string Model,
    string FirmwareVersion,
    string Status,
    IReadOnlyList<string> SupportedSignals,
    DateTimeOffset RegisteredAt,
    DateTimeOffset? RetiredAt,
    AssignmentResponse? CurrentAssignment)
{
    public static DeviceResponse From(Device d) => new(
        d.Id, d.SerialNumber, d.Type.ToString(), d.Model, d.FirmwareVersion, d.Status.ToString(),
        d.SupportedSignals.Select(s => s.ToString()).ToList(), d.RegisteredAt, d.RetiredAt,
        d.CurrentAssignment is { } current ? AssignmentResponse.From(current) : null);
}

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
