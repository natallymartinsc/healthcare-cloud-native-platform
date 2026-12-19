namespace Healthcare.Patients.Domain.Patients;

/// <summary>Append-only audit record of a change to a patient (FR-PAT-02).</summary>
public sealed class PatientHistoryEntry
{
    private PatientHistoryEntry()
    {
    }

    public Guid Id { get; private set; }

    public Guid PatientId { get; private set; }

    public PatientChangeType ChangeType { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public string Details { get; private set; } = string.Empty;

    internal static PatientHistoryEntry Create(Guid patientId, PatientChangeType type, DateTimeOffset occurredAt, string details) =>
        new()
        {
            Id = Guid.CreateVersion7(occurredAt),
            PatientId = patientId,
            ChangeType = type,
            OccurredAt = occurredAt,
            Details = details,
        };
}
