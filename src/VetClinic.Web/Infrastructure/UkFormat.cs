using System.Globalization;

namespace VetClinic.Web.Infrastructure;

public static class UkFormat
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("uk-UA");

    public const string DatePattern = "dd.MM.yyyy";
    public const string TimePattern = "HH:mm";

    public static string Date(DateOnly date) => date.ToString(DatePattern, CultureInfo.InvariantCulture);

    public static string Date(DateTime value) => value.ToString(DatePattern, CultureInfo.InvariantCulture);

    public static string Time(DateTime value) => value.ToString(TimePattern, CultureInfo.InvariantCulture);

    public static string Time(TimeOnly value) => value.ToString(TimePattern, CultureInfo.InvariantCulture);

    public static string DateTimeValue(DateTime value) => value.ToString(DatePattern + " " + TimePattern, CultureInfo.InvariantCulture);

    /// <summary>"11:00–11:30" (en dash).</summary>
    public static string TimeRange(DateTime start, DateTime end) => $"{Time(start)}–{Time(end)}";

    public static string TimeRange(TimeOnly start, TimeOnly end) => $"{Time(start)}–{Time(end)}";

    public static string Percent(decimal value) => value.ToString("0.##", Culture) + " %";

    /// <summary>Plain number without trailing zeros, e.g. 0,1 or 100.</summary>
    public static string Plain(decimal value) => value.ToString("0.##", Culture);

    public static string Number(decimal value) => value.ToString("F2", Culture);

    public static string Money(decimal value) => Number(value) + " грн";

    public static string Mg(decimal value) => Number(value) + " мг";

    public static string Kg(decimal value) => Number(value) + " кг";

    /// <summary>Age as "4 р. 9 міс.".</summary>
    public static string Age(DateOnly birthDate, DateOnly today)
    {
        var months = (today.Year - birthDate.Year) * 12 + today.Month - birthDate.Month;
        if (today.Day < birthDate.Day)
        {
            months--;
        }

        months = Math.Max(0, months);
        return $"{months / 12} р. {months % 12} міс.";
    }
}
