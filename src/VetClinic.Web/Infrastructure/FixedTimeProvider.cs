namespace VetClinic.Web.Infrastructure;

/// <summary>
/// Clock with a manually controlled "now". Clinic time is treated as UTC with zero offset.
/// </summary>
public class FixedTimeProvider : TimeProvider
{
    private readonly object _sync = new();
    private DateTimeOffset _now;

    public FixedTimeProvider(DateTime clinicNow)
    {
        SetNow(clinicNow);
    }

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow()
    {
        lock (_sync)
        {
            return _now;
        }
    }

    public void SetNow(DateTime clinicTime)
    {
        var value = new DateTimeOffset(DateTime.SpecifyKind(clinicTime, DateTimeKind.Unspecified), TimeSpan.Zero);
        lock (_sync)
        {
            _now = value;
        }
    }
}
