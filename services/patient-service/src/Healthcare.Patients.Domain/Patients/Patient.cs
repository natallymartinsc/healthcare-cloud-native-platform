using System.Globalization;
using System.Text.RegularExpressions;
using Healthcare.Patients.Domain.Common;

namespace Healthcare.Patients.Domain.Patients;

/// <summary>
/// Patient aggregate root. All state changes go through methods that enforce invariants
/// and append a history entry, so the audit trail cannot be bypassed.
/// </summary>
public sealed partial class Patient
{
    public const int MaxNameLength = 100;
    public const int MaxReasonLength = 500;
    public static readonly DateOnly MinBirthDate = new(1900, 1, 1);

    private readonly List<PatientHistoryEntry> _history = [];

    private Patient()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>Synthetic medical record number, format MRN-00000000. Never a real identifier.</summary>
    public string MedicalRecordNumber { get; private set; } = string.Empty;

    public string GivenName { get; private set; } = string.Empty;

    public string FamilyName { get; private set; } = string.Empty;

    public DateOnly BirthDate { get; private set; }

    public Sex Sex { get; private set; }

    public PatientStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public string? DeactivationReason { get; private set; }

    public IReadOnlyList<PatientHistoryEntry> History => _history;

    public static Patient Register(
        string? medicalRecordNumber,
        string? givenName,
        string? familyName,
        DateOnly? birthDate,
        Sex? sex,
        DateTimeOffset now)
    {
        var errors = new ValidationErrors();
        var mrn = medicalRecordNumber?.Trim() ?? string.Empty;
        if (!MrnPattern().IsMatch(mrn))
        {
            errors.Add(nameof(MedicalRecordNumber), "Must match the synthetic format MRN-00000000.");
        }

        var (given, family, birth, sexValue) = ValidateDemographics(givenName, familyName, birthDate, sex, now, errors);
        errors.ThrowIfAny();

        var utcNow = now.ToUniversalTime();
        var patient = new Patient
        {
            Id = Guid.CreateVersion7(utcNow),
            MedicalRecordNumber = mrn,
            GivenName = given,
            FamilyName = family,
            BirthDate = birth,
            Sex = sexValue,
            Status = PatientStatus.Active,
            CreatedAt = utcNow,
            UpdatedAt = utcNow,
        };
        patient._history.Add(PatientHistoryEntry.Create(patient.Id, PatientChangeType.Registered, utcNow, $"Registered {mrn}."));
        return patient;
    }

    public void UpdateDemographics(string? givenName, string? familyName, DateOnly? birthDate, Sex? sex, DateTimeOffset now)
    {
        var errors = new ValidationErrors();
        var (given, family, birth, sexValue) = ValidateDemographics(givenName, familyName, birthDate, sex, now, errors);
        errors.ThrowIfAny();
        EnsureActive("update");

        var changes = new List<string>();
        Track(nameof(GivenName), GivenName, given, changes);
        Track(nameof(FamilyName), FamilyName, family, changes);
        Track(nameof(BirthDate), BirthDate.ToString("O", CultureInfo.InvariantCulture), birth.ToString("O", CultureInfo.InvariantCulture), changes);
        Track(nameof(Sex), Sex.ToString(), sexValue.ToString(), changes);
        if (changes.Count == 0)
        {
            return;
        }

        GivenName = given;
        FamilyName = family;
        BirthDate = birth;
        Sex = sexValue;
        UpdatedAt = now.ToUniversalTime();
        _history.Add(PatientHistoryEntry.Create(Id, PatientChangeType.DemographicsUpdated, UpdatedAt, string.Join("; ", changes)));
    }

    public void Deactivate(string? reason, DateTimeOffset now)
    {
        var trimmed = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (trimmed is { Length: > MaxReasonLength })
        {
            var errors = new ValidationErrors();
            errors.Add("Reason", $"Must be at most {MaxReasonLength} characters.");
            errors.ThrowIfAny();
        }

        EnsureActive("deactivate");
        Status = PatientStatus.Inactive;
        DeactivationReason = trimmed;
        UpdatedAt = now.ToUniversalTime();
        _history.Add(PatientHistoryEntry.Create(Id, PatientChangeType.Deactivated, UpdatedAt, trimmed ?? "Deactivated."));
    }

    private void EnsureActive(string operation)
    {
        if (Status != PatientStatus.Active)
        {
            throw new DomainConflictException($"Cannot {operation} patient {Id} because it is {Status}.");
        }
    }

    private static (string Given, string Family, DateOnly Birth, Sex Sex) ValidateDemographics(
        string? givenName,
        string? familyName,
        DateOnly? birthDate,
        Sex? sex,
        DateTimeOffset now,
        ValidationErrors errors)
    {
        var given = ValidateName(givenName, nameof(GivenName), errors);
        var family = ValidateName(familyName, nameof(FamilyName), errors);

        var today = DateOnly.FromDateTime(now.UtcDateTime);
        if (birthDate is null)
        {
            errors.Add(nameof(BirthDate), "Is required.");
        }
        else if (birthDate < MinBirthDate || birthDate > today)
        {
            errors.Add(nameof(BirthDate), $"Must be between {MinBirthDate:yyyy-MM-dd} and today.");
        }

        if (sex is null || !Enum.IsDefined(sex.Value))
        {
            errors.Add(nameof(Sex), $"Must be one of: {string.Join(", ", Enum.GetNames<Sex>())}.");
        }

        return (given, family, birthDate ?? default, sex ?? Sex.Unknown);
    }

    private static string ValidateName(string? value, string field, ValidationErrors errors)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            errors.Add(field, "Is required.");
        }
        else if (trimmed.Length > MaxNameLength)
        {
            errors.Add(field, $"Must be at most {MaxNameLength} characters.");
        }

        return trimmed;
    }

    private static void Track(string field, string oldValue, string newValue, List<string> changes)
    {
        if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
        {
            changes.Add($"{field}: '{oldValue}' -> '{newValue}'");
        }
    }

    [GeneratedRegex(@"^MRN-\d{8}$", RegexOptions.CultureInvariant)]
    private static partial Regex MrnPattern();
}
