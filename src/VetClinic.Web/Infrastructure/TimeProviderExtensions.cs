namespace VetClinic.Web.Infrastructure;

public static class TimeProviderExtensions
{
    public static DateTime GetClinicNow(this TimeProvider tp) => tp.GetLocalNow().DateTime;

    public static DateOnly GetClinicToday(this TimeProvider tp) => DateOnly.FromDateTime(tp.GetClinicNow());
}
