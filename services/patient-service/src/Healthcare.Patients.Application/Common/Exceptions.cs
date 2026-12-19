namespace Healthcare.Patients.Application.Common;

/// <summary>Requested resource does not exist. Maps to HTTP 404.</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>Request conflicts with persisted state (unique key, concurrent update). Maps to HTTP 409.</summary>
public sealed class ConflictException(string message, Exception? inner = null) : Exception(message, inner);
