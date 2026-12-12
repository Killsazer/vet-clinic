namespace VetClinic.Web.Models;

public class Vaccination
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public VaccineType Type { get; set; }

    public DateOnly VaccinatedOn { get; set; }

    public DateOnly NextDueOn { get; set; }
}
