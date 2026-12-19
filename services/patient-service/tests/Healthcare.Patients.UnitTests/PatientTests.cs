using Healthcare.Patients.Domain.Common;
using Healthcare.Patients.Domain.Patients;

namespace Healthcare.Patients.UnitTests;

public class PatientTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);

    private static Patient NewPatient() =>
        Patient.Register("MRN-00000001", " Ana ", "Souza", new DateOnly(1980, 5, 1), Sex.Female, Now);

    [Fact]
    public void Register_valid_input_creates_active_patient_with_trimmed_names_and_history()
    {
        var patient = NewPatient();

        Assert.Equal("Ana", patient.GivenName);
        Assert.Equal(PatientStatus.Active, patient.Status);
        Assert.Equal(Now, patient.CreatedAt);
        var entry = Assert.Single(patient.History);
        Assert.Equal(PatientChangeType.Registered, entry.ChangeType);
    }

    [Fact]
    public void FR_PAT_01_Register_reports_all_invalid_fields_at_once()
    {
        var ex = Assert.Throws<DomainValidationException>(() =>
            Patient.Register("12345", "", new string('x', 101), new DateOnly(1899, 12, 31), null, Now));

        Assert.Equal(
            ["BirthDate", "FamilyName", "GivenName", "MedicalRecordNumber", "Sex"],
            ex.Errors.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Register_rejects_birth_date_in_the_future()
    {
        var ex = Assert.Throws<DomainValidationException>(() =>
            Patient.Register("MRN-00000001", "Ana", "Souza", DateOnly.FromDateTime(Now.UtcDateTime).AddDays(1), Sex.Female, Now));

        Assert.Contains("BirthDate", ex.Errors.Keys);
    }

    [Fact]
    public void Register_rejects_undefined_enum_value()
    {
        var ex = Assert.Throws<DomainValidationException>(() =>
            Patient.Register("MRN-00000001", "Ana", "Souza", new DateOnly(1980, 1, 1), (Sex)42, Now));

        Assert.Contains("Sex", ex.Errors.Keys);
    }

    [Fact]
    public void FR_PAT_02_Update_records_only_changed_fields_in_history()
    {
        var patient = NewPatient();

        patient.UpdateDemographics("Ana", "Lima", new DateOnly(1980, 5, 1), Sex.Female, Now.AddHours(1));

        Assert.Equal("Lima", patient.FamilyName);
        Assert.Equal(Now.AddHours(1), patient.UpdatedAt);
        var entry = patient.History[^1];
        Assert.Equal(PatientChangeType.DemographicsUpdated, entry.ChangeType);
        Assert.Equal("FamilyName: 'Souza' -> 'Lima'", entry.Details);
    }

    [Fact]
    public void Update_without_changes_does_not_add_history()
    {
        var patient = NewPatient();

        patient.UpdateDemographics("Ana", "Souza", new DateOnly(1980, 5, 1), Sex.Female, Now.AddHours(1));

        Assert.Single(patient.History);
        Assert.Equal(Now, patient.UpdatedAt);
    }

    [Fact]
    public void Deactivated_patient_cannot_be_updated_or_deactivated_again()
    {
        var patient = NewPatient();
        patient.Deactivate("Transferred", Now.AddDays(1));

        Assert.Equal(PatientStatus.Inactive, patient.Status);
        Assert.Equal("Transferred", patient.DeactivationReason);
        Assert.Throws<DomainConflictException>(() => patient.Deactivate(null, Now.AddDays(2)));
        Assert.Throws<DomainConflictException>(() =>
            patient.UpdateDemographics("Ana", "Lima", new DateOnly(1980, 5, 1), Sex.Female, Now.AddDays(2)));
    }

    [Fact]
    public void Times_are_normalized_to_utc()
    {
        var local = new DateTimeOffset(2026, 12, 18, 7, 0, 0, TimeSpan.FromHours(-3));

        var patient = Patient.Register("MRN-00000001", "Ana", "Souza", new DateOnly(1980, 1, 1), Sex.Female, local);

        Assert.Equal(TimeSpan.Zero, patient.CreatedAt.Offset);
        Assert.Equal(local, patient.CreatedAt);
    }
}
