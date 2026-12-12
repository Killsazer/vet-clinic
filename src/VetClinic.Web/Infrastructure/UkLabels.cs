using VetClinic.Web.Models;

namespace VetClinic.Web.Infrastructure;

public static class UkLabels
{
    public static string Of(Species species) => species switch
    {
        Species.Dog => "Собака",
        Species.Cat => "Кіт",
        Species.Rabbit => "Кролик",
        _ => species.ToString()
    };

    public static string Of(AppointmentType type) => type switch
    {
        AppointmentType.Consultation => "Консультація",
        AppointmentType.Vaccination => "Вакцинація",
        AppointmentType.Dental => "Стоматологія",
        _ => type.ToString()
    };

    public static string Of(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Scheduled => "Заплановано",
        AppointmentStatus.Completed => "Завершено",
        AppointmentStatus.Cancelled => "Скасовано",
        AppointmentStatus.NoShow => "Неявка",
        _ => status.ToString()
    };

    public static string Of(VaccineType type) => type switch
    {
        VaccineType.Rabies => "Сказ",
        VaccineType.Complex => "Комплексна",
        VaccineType.Rhd => "ГХВК",
        _ => type.ToString()
    };

    public static string Of(VaccinationState state) => state switch
    {
        VaccinationState.Ok => "Актуально",
        VaccinationState.DueSoon => "Незабаром",
        VaccinationState.Overdue => "Протерміновано",
        VaccinationState.Missing => "Відсутнє",
        _ => state.ToString()
    };

    private static readonly (WorkDays Day, string Label)[] DayLabels =
    [
        (WorkDays.Mon, "Пн"), (WorkDays.Tue, "Вт"), (WorkDays.Wed, "Ср"), (WorkDays.Thu, "Чт"),
        (WorkDays.Fri, "Пт"), (WorkDays.Sat, "Сб"), (WorkDays.Sun, "Нд")
    ];

    public static string Of(WorkDays days) =>
        string.Join(", ", DayLabels.Where(d => days.HasFlag(d.Day)).Select(d => d.Label));
}
