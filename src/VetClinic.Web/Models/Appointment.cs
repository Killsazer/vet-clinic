using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinic.Web.Models;

public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public DateTime StartTime { get; set; }

    public int DurationMinutes { get; set; }

    [NotMapped]
    public DateTime EndTime => StartTime.AddMinutes(DurationMinutes);

    public AppointmentType Type { get; set; }

    public bool IsUrgent { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;

    [StringLength(500, ErrorMessage = "Примітка — до {1} символів.")]
    public string? Notes { get; set; }

    public decimal EstimatedPrice { get; set; }

    public decimal? FinalPrice { get; set; }

    /// <summary>Completed visits of the owner before this one, fixed when the appointment is completed.</summary>
    public int? CompletedVisitsBefore { get; set; }

    public DateTime CreatedAt { get; set; }
}
