using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models;

public class Pet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Вкажіть кличку тварини.")]
    [StringLength(50, ErrorMessage = "Кличка має містити до {1} символів.")]
    public string Name { get; set; } = string.Empty;

    public Species Species { get; set; }

    public DateOnly BirthDate { get; set; }

    public decimal WeightKg { get; set; }

    public int OwnerId { get; set; }
    public Owner? Owner { get; set; }

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
}
