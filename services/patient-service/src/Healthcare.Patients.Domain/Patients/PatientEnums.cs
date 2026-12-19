namespace Healthcare.Patients.Domain.Patients;

public enum Sex
{
    Unknown = 0,
    Female = 1,
    Male = 2,
    Other = 3,
}

public enum PatientStatus
{
    Active = 0,
    Inactive = 1,
}

public enum PatientChangeType
{
    Registered = 0,
    DemographicsUpdated = 1,
    Deactivated = 2,
}
