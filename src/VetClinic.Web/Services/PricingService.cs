using VetClinic.Web.Models;

namespace VetClinic.Web.Services;

public class PricingService : IPricingService
{
    public PriceBreakdown CalculatePrice(AppointmentType type, int durationMinutes, bool isUrgent, int completedVisitsBefore)
    {
        if (completedVisitsBefore < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(completedVisitsBefore), completedVisitsBefore,
                "Кількість завершених візитів не може бути від'ємною.");
        }

        if (durationMinutes < ClinicRules.MinDurationMinutes || durationMinutes > ClinicRules.MaxDurationMinutes
            || durationMinutes % ClinicRules.SlotStepMinutes != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationMinutes), durationMinutes,
                $"Тривалість прийому має бути від {ClinicRules.MinDurationMinutes} до {ClinicRules.MaxDurationMinutes} хвилин з кроком {ClinicRules.SlotStepMinutes} хвилин.");
        }

        var basePrice = type switch
        {
            AppointmentType.Consultation => ClinicRules.ConsultationPrice,
            AppointmentType.Vaccination => ClinicRules.VaccinationPrice,
            AppointmentType.Dental => ClinicRules.DentalPrice,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Невідомий тип прийому.")
        };

        var extraBlocks = Math.Max(0, (durationMinutes - ClinicRules.IncludedMinutes) / ClinicRules.SlotStepMinutes);
        var durationExtra = Round(extraBlocks * ClinicRules.ExtraBlockPrice);

        var surcharge = isUrgent
            ? Round((basePrice + durationExtra) * ClinicRules.UrgentSurchargePercent / 100m)
            : 0m;

        var subtotal = basePrice + durationExtra + surcharge;

        var discount = completedVisitsBefore >= ClinicRules.LoyaltyMinCompletedVisits
            ? Round(subtotal * ClinicRules.LoyaltyDiscountPercent / 100m)
            : 0m;

        return new PriceBreakdown(basePrice, durationExtra, surcharge, subtotal, discount, subtotal - discount);
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
