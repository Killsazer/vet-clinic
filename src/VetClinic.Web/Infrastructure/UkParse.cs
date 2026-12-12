using System.Globalization;

namespace VetClinic.Web.Infrastructure;

public static class UkParse
{
    public const string DateFormatError = "Вкажіть дату у форматі дд.мм.рррр.";

    private const NumberStyles DecimalStyles =
        NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite |
        NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

    public static bool TryDate(string? input, out DateOnly date) =>
        DateOnly.TryParseExact(input?.Trim(), UkFormat.DatePattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>Query-string dates: "dd.MM.yyyy" first, then "yyyy-MM-dd".</summary>
    public static bool TryQueryDate(string? input, out DateOnly date) =>
        TryDate(input, out date) ||
        DateOnly.TryParseExact(input?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>Accepts both "4,5" and "4.5".</summary>
    public static bool TryDecimal(string? input, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        return decimal.TryParse(input.Replace(',', '.'), DecimalStyles, CultureInfo.InvariantCulture, out value);
    }

    public static bool TryTime(string? input, out TimeOnly time) =>
        TimeOnly.TryParseExact(input?.Trim(), UkFormat.TimePattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
}
