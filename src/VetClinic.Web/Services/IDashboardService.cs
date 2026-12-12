namespace VetClinic.Web.Services;

public interface IDashboardService
{
    Task<DashboardData> GetAsync();
}
