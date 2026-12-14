using VetClinic.Web.Infrastructure;

namespace VetClinic.Web.Services;

public static class WeightMessages
{
    public static readonly string OutOfRange =
        $"Вага має бути від {UkFormat.Plain(ClinicRules.MinWeightKg)} до {UkFormat.Plain(ClinicRules.MaxWeightKg)} кг.";

    public const string NotANumber = "Вкажіть вагу числом, напр. 4,5.";
}
