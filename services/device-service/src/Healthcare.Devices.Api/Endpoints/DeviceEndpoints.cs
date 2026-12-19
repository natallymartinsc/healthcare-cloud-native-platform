using Healthcare.Devices.Application.Common;
using Healthcare.Devices.Application.Devices;
using Healthcare.Devices.Domain.Devices;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Healthcare.Devices.Api.Endpoints;

public static class DeviceEndpoints
{
    public static IEndpointRouteBuilder MapDeviceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/devices").WithTags("Devices");

        group.MapPost("/", async Task<Created<DeviceResponse>> (RegisterDeviceRequest request, DeviceManagement devices, CancellationToken ct) =>
        {
            var device = await devices.RegisterAsync(
                new RegisterDeviceCommand(request.SerialNumber, ParseEnum<DeviceType>(request.Type), request.Model, request.FirmwareVersion), ct);
            return TypedResults.Created($"/api/v1/devices/{device.Id}", DeviceResponse.From(device));
        });

        group.MapGet("/", async Task<Ok<PagedResponse<DeviceResponse>>> (
            string? search, string? status, Guid? patientId, int? page, int? pageSize, DeviceManagement devices, CancellationToken ct) =>
        {
            var result = await devices.SearchAsync(new DeviceSearch(search, ParseEnum<DeviceStatus>(status), patientId), new PageRequest(page, pageSize), ct);
            return TypedResults.Ok(new PagedResponse<DeviceResponse>(
                result.Items.Select(DeviceResponse.From).ToList(), result.Page, result.PageSize, result.TotalCount));
        });

        group.MapGet("/{id:guid}", async Task<Ok<DeviceResponse>> (Guid id, DeviceManagement devices, CancellationToken ct) =>
            TypedResults.Ok(DeviceResponse.From(await devices.GetAsync(id, ct))));

        group.MapPost("/{id:guid}/retire", async Task<Ok<DeviceResponse>> (Guid id, DeviceManagement devices, CancellationToken ct) =>
            TypedResults.Ok(DeviceResponse.From(await devices.RetireAsync(id, ct))));

        // Without "at": full assignment history. With "at": the single assignment valid at that instant (FR-DEV-03).
        group.MapGet("/{id:guid}/assignments", async Task<IResult> (Guid id, DateTimeOffset? at, DeviceManagement devices, CancellationToken ct) =>
        {
            if (at is { } instant)
            {
                return TypedResults.Ok(AssignmentResponse.From(await devices.GetAssignmentAtAsync(id, instant, ct)));
            }

            var device = await devices.GetAsync(id, ct);
            return TypedResults.Ok(device.Assignments.OrderBy(a => a.AssignedAt).Select(AssignmentResponse.From).ToList());
        });

        group.MapPost("/{id:guid}/assignments", async Task<Created<AssignmentResponse>> (Guid id, AssignDeviceRequest request, DeviceManagement devices, CancellationToken ct) =>
        {
            var assignment = await devices.AssignAsync(id, request.PatientId, request.AssignedAt, ct);
            return TypedResults.Created($"/api/v1/devices/{id}/assignments", AssignmentResponse.From(assignment));
        });

        group.MapPost("/{id:guid}/assignments/current/end", async Task<Ok<AssignmentResponse>> (Guid id, EndAssignmentRequest? request, DeviceManagement devices, CancellationToken ct) =>
            TypedResults.Ok(AssignmentResponse.From(await devices.EndCurrentAssignmentAsync(id, request?.UnassignedAt, ct))));

        return app;
    }

    private static T? ParseEnum<T>(string? value)
        where T : struct, Enum =>
        !string.IsNullOrWhiteSpace(value) && !int.TryParse(value, out _) && Enum.TryParse<T>(value, ignoreCase: true, out var parsed)
            ? parsed
            : null;
}
