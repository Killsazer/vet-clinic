namespace VetClinic.Web.Services;

public static class ClinicRules
{
    public const int BookingHorizonDays = 60;
    public const int SlotStepMinutes = 15;
    public const int MinDurationMinutes = 15, MaxDurationMinutes = 120;
    public const int MaxActiveAppointmentsPerPet = 3;
    public const int CancelMinHoursBefore = 2;
    public const int NoShowGraceMinutes = 15;
    public const int IncludedMinutes = 30;
    public const decimal ExtraBlockPrice = 150.00m;         // за кожні повні 15 хв понад 30
    public const decimal UrgentSurchargePercent = 25m;
    public const int LoyaltyMinCompletedVisits = 4;         // знижка на 5-й і далі
    public const decimal LoyaltyDiscountPercent = 10m;
    public const decimal MinWeightKg = 0.1m, MaxWeightKg = 100.0m;
    public const int DueSoonDays = 30;
    public const int MaxPetAgeYears = 30;

    public const decimal ConsultationPrice = 500.00m;
    public const decimal VaccinationPrice = 350.00m;
    public const decimal DentalPrice = 900.00m;

    public const int RabiesMinAgeDays = 84, RabiesIntervalDays = 365;
    public const int ComplexMinAgeDays = 42, ComplexSeriesIntervalDays = 28, ComplexAnnualIntervalDays = 365;
    public const int ComplexAdultAgeDays = 365;
    public const int RhdMinAgeDays = 70, RhdIntervalDays = 180;
}
