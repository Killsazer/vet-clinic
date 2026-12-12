using System.Runtime.CompilerServices;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace VetClinic.UITests.Infrastructure;

/// <summary>
/// Base class for UI tests: fresh seeded database, fixed clock and a new Chrome instance per test.
/// Saves a screenshot when a test does not reach <see cref="Pass"/>; with UI_CAPTURE_STEPS=1 also
/// captures the final state of every test.
/// </summary>
public abstract class UiTestBase : WebHelpers, IDisposable
{
    private bool _passed;

    protected UiTestBase(WebAppFixture fixture) : base(CreateContext(fixture))
    {
        Fixture = fixture;
    }

    protected WebAppFixture Fixture { get; }

    protected static bool CaptureSteps => Environment.GetEnvironmentVariable("UI_CAPTURE_STEPS") == "1";

    protected static string ScreenshotsDir
    {
        get
        {
            var dir = Environment.GetEnvironmentVariable("UI_SCREENSHOTS_DIR");
            return string.IsNullOrWhiteSpace(dir) ? Path.Combine(AppContext.BaseDirectory, "screenshots") : dir;
        }
    }

    /// <summary>First line of every test: names the test for screenshots and timings.</summary>
    protected void Begin([CallerMemberName] string name = "") =>
        Ctx.TestName = $"{GetType().Name}.{name}";

    /// <summary>Last line of every test: marks success and captures the final state in step mode.</summary>
    protected void Pass()
    {
        _passed = true;
        if (CaptureSteps) Snap("final");
    }

    /// <summary>Intermediate screenshot, only in step mode.</summary>
    protected void Step(string label)
    {
        if (CaptureSteps) Snap(label);
    }

    protected void SetNow(DateTime clinicNow) => Fixture.SetNow(clinicNow);

    private void Snap(string label) =>
        SaveScreenshot(Path.Combine(ScreenshotsDir, "steps"), $"{Ctx.TestName}.{label}");

    private void SaveScreenshot(string dir, string name)
    {
        try
        {
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, name + ".png");
            ((ITakesScreenshot)Driver).GetScreenshot().SaveAsFile(file);
            File.WriteAllText(Path.Combine(dir, name + ".url.txt"),
                $"{Driver.Url}{Environment.NewLine}{DateTime.Now:yyyy-MM-dd HH:mm:ss}{Environment.NewLine}");
        }
        catch (WebDriverException)
        {
            // browser may already be gone; nothing to capture
        }
    }

    public void Dispose()
    {
        try
        {
            if (!_passed)
            {
                DismissAlertIfAny();
                SaveScreenshot(Path.Combine(ScreenshotsDir, "failures"),
                    $"{(Ctx.TestName.Length > 0 ? Ctx.TestName : GetType().Name)}.{DateTime.Now:yyyyMMdd-HHmmss}");
            }
        }
        finally
        {
            Driver.Quit();
            Driver.Dispose();
        }
        GC.SuppressFinalize(this);
    }

    private void DismissAlertIfAny()
    {
        try
        {
            Driver.SwitchTo().Alert().Dismiss();
        }
        catch (WebDriverException)
        {
        }
    }

    private static UiContext CreateContext(WebAppFixture fixture)
    {
        fixture.ResetDatabase();

        var options = new ChromeOptions();
        if (Environment.GetEnvironmentVariable("UI_HEADED") != "1")
            options.AddArgument("--headless=new");
        options.AddArgument("--window-size=1400,1000");
        options.AddArgument("--lang=uk-UA");
        options.AddArgument("--disable-search-engine-choice-screen");
        options.AddArgument("--no-first-run");

        var service = ChromeDriverService.CreateDefaultService();
        service.HideCommandPromptWindow = true;
        service.SuppressInitialDiagnosticInformation = true;

        // implicit waits stay at the driver default (0); only explicit WebDriverWait is used
        var driver = new ChromeDriver(service, options);

        // an element found in one poll may be replaced by the next render; such a poll is simply repeated
        var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));
        wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));

        return new UiContext
        {
            Driver = driver,
            Wait = wait,
            BaseUrl = fixture.BaseUrl,
            TimingsFile = PrepareTimingsFile(fixture)
        };
    }

    private static string? PrepareTimingsFile(WebAppFixture fixture)
    {
        var dir = Environment.GetEnvironmentVariable("VETCLINIC_ARTIFACTS_DIR");
        if (string.IsNullOrWhiteSpace(dir))
        {
            var defaultDir = Path.GetFullPath(Path.Combine(fixture.SolutionRoot, "..", "_work", "artifacts"));
            if (!Directory.Exists(defaultDir)) return null;
            dir = defaultDir;
        }
        var runs = Path.Combine(dir, "runs");
        Directory.CreateDirectory(runs);
        return Path.Combine(runs, "page-timings.csv");
    }
}
