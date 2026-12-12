using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models;

public class Veterinarian
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Specialization { get; set; } = string.Empty;

    public WorkDays WorkDays { get; set; }

    public TimeOnly WorkStart { get; set; }
    public TimeOnly WorkEnd { get; set; }

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public bool WorksOn(DayOfWeek day) => (WorkDays & ToWorkDay(day)) != WorkDays.None;

    public static WorkDays ToWorkDay(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => WorkDays.Mon,
        DayOfWeek.Tuesday => WorkDays.Tue,
        DayOfWeek.Wednesday => WorkDays.Wed,
        DayOfWeek.Thursday => WorkDays.Thu,
        DayOfWeek.Friday => WorkDays.Fri,
        DayOfWeek.Saturday => WorkDays.Sat,
        _ => WorkDays.Sun
    };
}
