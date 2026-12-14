using System.Diagnostics;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace VetClinic.UITests.Infrastructure;

/// <summary>Per-test browser state shared by the test class and its page objects.</summary>
public class UiContext
{
    public required IWebDriver Driver { get; init; }
    public required WebDriverWait Wait { get; init; }
    public required string BaseUrl { get; init; }
    public string TestName { get; set; } = "";
    public string? TimingsFile { get; init; }
}

/// <summary>
/// Explicit-wait helpers. Elements are located only by data-testid; every wait goes through WebDriverWait.
/// </summary>
public abstract class WebHelpers
{
    protected WebHelpers(UiContext ctx) => Ctx = ctx;

    protected UiContext Ctx { get; }
    protected IWebDriver Driver => Ctx.Driver;
    protected WebDriverWait Wait => Ctx.Wait;

    public static By TestId(string testId) => By.CssSelector($"[data-testid='{testId}']");

    /// <summary>Navigates to a path and waits until the layout (brand) is visible; logs the load time.</summary>
    public void Open(string path)
    {
        var sw = Stopwatch.StartNew();
        Driver.Navigate().GoToUrl(Ctx.BaseUrl + path);
        WaitVisible("brand");
        sw.Stop();
        LogTiming(path, sw.ElapsedMilliseconds);
    }

    public IWebElement WaitVisible(string testId)
    {
        try
        {
            return Wait.Until(d =>
            {
                var el = d.FindElements(TestId(testId)).FirstOrDefault();
                return el is { Displayed: true } ? el : null;
            })!;
        }
        catch (WebDriverTimeoutException)
        {
            throw new Xunit.Sdk.XunitException($"Element [{testId}] is not visible. URL: {Driver.Url}");
        }
    }

    /// <summary>Waits until the element's trimmed text equals the expected value and returns it.</summary>
    public string WaitText(string testId, string expected)
    {
        try
        {
            Wait.Until(d => d.FindElements(TestId(testId)).FirstOrDefault() is { Displayed: true } el
                            && Normalize(el.Text) == expected);
            return expected;
        }
        catch (WebDriverTimeoutException)
        {
            var actual = Driver.FindElements(TestId(testId)).FirstOrDefault()?.Text;
            throw new Xunit.Sdk.XunitException(
                $"Element [{testId}]: expected text «{expected}», actual «{(actual == null ? "<missing>" : Normalize(actual))}». URL: {Driver.Url}");
        }
    }

    public string TextOf(string testId) => Normalize(WaitVisible(testId).Text);

    public void WaitUrlContains(string fragment)
    {
        try
        {
            Wait.Until(d => d.Url.Contains(fragment, StringComparison.OrdinalIgnoreCase));
        }
        catch (WebDriverTimeoutException)
        {
            throw new Xunit.Sdk.XunitException($"URL does not contain «{fragment}». Actual: {Driver.Url}");
        }
    }

    public void Type(string testId, string text)
    {
        var el = WaitVisible(testId);
        el.Clear();
        if (text.Length > 0) el.SendKeys(text);
    }

    public void Select(string testId, string value) =>
        new SelectElement(WaitVisible(testId)).SelectByValue(value);

    public void SelectText(string testId, string text) =>
        new SelectElement(WaitVisible(testId)).SelectByText(text);

    public string SelectedText(string testId) =>
        Normalize(new SelectElement(WaitVisible(testId)).SelectedOption.Text);

    public string SelectedValue(string testId) =>
        new SelectElement(WaitVisible(testId)).SelectedOption.GetDomProperty("value") ?? "";

    public string ValueOf(string testId) => WaitVisible(testId).GetDomProperty("value") ?? "";

    public void SetChecked(string testId, bool value)
    {
        var el = WaitVisible(testId);
        if (el.Selected != value) el.Click();
    }

    /// <summary>No waiting: call only after the page is confirmed loaded.</summary>
    public bool IsPresent(string testId) => Driver.FindElements(TestId(testId)).Count > 0;

    /// <summary>Clicks an element that triggers navigation and waits until the browser shows a new document.</summary>
    public void ClickAndWaitReload(string testId) => ClickAndWaitReload(WaitVisible(testId));

    public void ClickAndWaitReload(IWebElement element)
    {
        var token = MarkDocument();
        element.Click();
        WaitNewDocument(token);
    }

    /// <summary>Clicks a button guarded by window.confirm(), accepts the dialog and waits for the reload.</summary>
    public void ClickConfirmAndWaitReload(string testId)
    {
        var token = MarkDocument();
        WaitVisible(testId).Click();
        AcceptConfirm();
        WaitNewDocument(token);
    }

    public void AcceptConfirm() => Wait.Until(d => d.SwitchTo().Alert()).Accept();

    public void Refresh()
    {
        var token = MarkDocument();
        Driver.Navigate().Refresh();
        WaitNewDocument(token);
    }

    public void Back()
    {
        var token = MarkDocument();
        Driver.Navigate().Back();
        WaitNewDocument(token);
    }

    /// <summary>Tags the current document with a unique token; a document loaded after navigation will not have it.</summary>
    private string MarkDocument()
    {
        var token = Guid.NewGuid().ToString("N");
        ((IJavaScriptExecutor)Driver).ExecuteScript(
            "document.documentElement.setAttribute('data-page-token', arguments[0]);", token);
        return token;
    }

    /// <summary>
    /// Waits until the token is gone (the old document was replaced) and the new page shows the layout.
    /// While the browser swaps documents, any driver call may fail (stale or detached node, script context
    /// destroyed), so every WebDriverException during polling only means "not yet".
    /// </summary>
    private void WaitNewDocument(string token)
    {
        var reload = new WebDriverWait(Driver, Wait.Timeout);
        reload.IgnoreExceptionTypes(typeof(WebDriverException));
        try
        {
            reload.Until(d => d.FindElements(TestId("brand")).FirstOrDefault() is { Displayed: true }
                              && ((IJavaScriptExecutor)d).ExecuteScript(
                                  "return document.readyState !== 'loading' && " +
                                  "document.documentElement.getAttribute('data-page-token') !== arguments[0];",
                                  token) is true);
        }
        catch (WebDriverTimeoutException)
        {
            throw new Xunit.Sdk.XunitException($"Page did not reload within {Wait.Timeout.TotalSeconds} s. URL: {Driver.Url}");
        }
    }

    /// <summary>Data rows of a table (tbody tr), excluding the "*-empty" placeholder (on the row or inside it).</summary>
    public IReadOnlyList<IWebElement> Rows(string tableTestId)
    {
        WaitVisible(tableTestId);
        return Driver.FindElements(By.CssSelector($"[data-testid='{tableTestId}'] tbody tr"))
            .Where(r => !(r.GetDomAttribute("data-testid") ?? "").EndsWith("-empty")
                        && r.FindElements(By.CssSelector("[data-testid$='-empty']")).Count == 0)
            .ToList();
    }

    /// <summary>Waits for a link with exactly this visible text inside the table (e.g. a pet or owner name).</summary>
    public IWebElement WaitLink(string tableTestId, string text)
    {
        try
        {
            return Wait.Until(d => d.FindElements(By.CssSelector($"[data-testid='{tableTestId}'] a"))
                .FirstOrDefault(a => Normalize(a.Text) == text))!;
        }
        catch (WebDriverTimeoutException)
        {
            throw new Xunit.Sdk.XunitException($"Table [{tableTestId}] has no link «{text}». URL: {Driver.Url}");
        }
    }

    public int RowCount(string tableTestId) => Rows(tableTestId).Count;

    public void WaitRowCount(string tableTestId, int expected)
    {
        try
        {
            Wait.Until(_ => RowCount(tableTestId) == expected);
        }
        catch (WebDriverTimeoutException)
        {
            throw new Xunit.Sdk.XunitException(
                $"Table [{tableTestId}]: expected {expected} rows, actual {RowCount(tableTestId)}. URL: {Driver.Url}");
        }
    }

    public IReadOnlyList<string> RowTexts(string tableTestId) =>
        Rows(tableTestId).Select(r => Normalize(r.Text)).ToList();

    /// <summary>Id from the current URL, e.g. /Owners/Details/5 → 5.</summary>
    public int IdFromUrl(string marker)
    {
        WaitUrlContains(marker);
        var path = new Uri(Driver.Url).AbsolutePath;
        var tail = path[(path.IndexOf(marker, StringComparison.OrdinalIgnoreCase) + marker.Length)..];
        return int.Parse(tail.Trim('/').Split('/')[0]);
    }

    public static string Normalize(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private void LogTiming(string path, long ms)
    {
        if (Ctx.TimingsFile == null) return;
        try
        {
            File.AppendAllText(Ctx.TimingsFile, $"{Ctx.TestName};{path};{ms}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // timings are informational only
        }
    }
}
