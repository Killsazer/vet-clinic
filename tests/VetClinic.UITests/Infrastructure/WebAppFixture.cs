using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using VetClinic.Web;
using VetClinic.Web.Data;
using VetClinic.Web.Infrastructure;

namespace VetClinic.UITests.Infrastructure;

/// <summary>
/// Hosts the web app in-process (Kestrel on 127.0.0.1) with a temporary SQLite database
/// and a controllable clinic clock. Shared by all UI test classes.
/// </summary>
public class WebAppFixture : IAsyncLifetime
{
    public static readonly DateTime DefaultNow = new(2027, 3, 1, 8, 0, 0);

    private WebApplication? _app;
    private string _dbPath = "";

    public string BaseUrl { get; private set; } = "";
    public string SolutionRoot { get; } = FindSolutionRoot();

    public async Task InitializeAsync()
    {
        var port = Environment.GetEnvironmentVariable("VETCLINIC_UITEST_PORT") ?? "5199";
        BaseUrl = $"http://127.0.0.1:{port}";
        _dbPath = Path.Combine(Path.GetTempPath(), $"vetclinic-uitest-{Guid.NewGuid():N}.db");

        _app = Program.BuildApp(new WebApplicationOptions
        {
            EnvironmentName = Program.UiTestEnvironment,
            ContentRootPath = Path.Combine(SolutionRoot, "src", "VetClinic.Web"),
            ApplicationName = "VetClinic.Web",
            Args =
            [
                $"--urls={BaseUrl}",
                $"--ConnectionStrings:Default=Data Source={_dbPath}"
            ]
        });

        await _app.StartAsync();
    }

    public void ResetDatabase()
    {
        using (var scope = Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<VetClinicDbContext>();
            db.Database.EnsureDeleted();
            db.Database.EnsureCreated();
            DbSeeder.Seed(db);
        }
        SetNow(DefaultNow);
    }

    public void SetNow(DateTime clinicNow) =>
        Services.GetRequiredService<FixedTimeProvider>().SetNow(clinicNow);

    private IServiceProvider Services =>
        _app?.Services ?? throw new InvalidOperationException("App is not started.");

    public async Task DisposeAsync()
    {
        if (_app != null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }

        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-shm", "-wal" })
        {
            var file = _dbPath + suffix;
            if (File.Exists(file)) File.Delete(file);
        }
    }

    private static string FindSolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "VetClinic.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("VetClinic.sln not found above " + AppContext.BaseDirectory);
    }
}

[CollectionDefinition("UI")]
public class UiCollection : ICollectionFixture<WebAppFixture>
{
}
