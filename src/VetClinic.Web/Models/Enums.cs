namespace VetClinic.Web.Models;

public enum Species
{
    Dog = 1,
    Cat = 2,
    Rabbit = 3
}

[Flags]
public enum SpeciesFlags
{
    None = 0,
    Dog = 1,
    Cat = 2,
    Rabbit = 4
}

[Flags]
public enum WorkDays
{
    None = 0,
    Mon = 1,
    Tue = 2,
    Wed = 4,
    Thu = 8,
    Fri = 16,
    Sat = 32,
    Sun = 64
}

public enum AppointmentType
{
    Consultation = 1,
    Vaccination = 2,
    Dental = 3
}

public enum AppointmentStatus
{
    Scheduled = 1,
    Completed = 2,
    Cancelled = 3,
    NoShow = 4
}

public enum VaccineType
{
    Rabies = 1,
    Complex = 2,
    Rhd = 3
}

public enum VaccinationState
{
    Ok = 1,
    DueSoon = 2,
    Overdue = 3,
    Missing = 4
}
