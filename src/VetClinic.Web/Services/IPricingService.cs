using VetClinic.Web.Models;

namespace VetClinic.Web.Services;

public interface IPricingService
{
    PriceBreakdown CalculatePrice(AppointmentType type, int durationMinutes, bool isUrgent, int completedVisitsBefore);
}
