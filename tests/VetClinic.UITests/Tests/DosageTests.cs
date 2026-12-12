using VetClinic.UITests.Infrastructure;
using VetClinic.UITests.Pages;

namespace VetClinic.UITests.Tests;

[Collection("UI")]
public class DosageTests : UiTestBase
{
    public DosageTests(WebAppFixture fixture) : base(fixture)
    {
    }

    /// <summary>
    /// UI-07. Калькулятор дози: доза рівно на максимумі без примітки, обмеження максимумом із розрахунковим
    /// значенням, вага поза діапазоном, препарат не для цього виду і підняття дози до мінімальної.
    /// </summary>
    [Fact]
    public void DoseCalculator_Boundaries_ShowsResultNotesAndErrors()
    {
        Begin();
        var dosage = new DosagePage(Ctx).OpenPage();

        // exactly at max: 50 kg × 10 mg/kg = 500 mg
        dosage.Calculate(1, "Собака", "50");
        WaitText("dose-result", "500,00 мг");
        Assert.False(IsPresent("dose-adjust-note"));
        Assert.False(IsPresent("form-error"));

        // just above max
        dosage.Calculate(1, "Собака", "50,1");
        WaitText("dose-result", "500,00 мг");
        WaitText("dose-raw", "Розрахунково: 501,00 мг");
        WaitText("dose-adjust-note", "Дозу обмежено максимальною (500,00 мг).");

        // weight out of range
        dosage.Calculate(1, "Собака", "100,5");
        WaitText("form-error", "Вага має бути від 0,1 до 100 кг.");
        Assert.False(IsPresent("dose-result"));

        // species not allowed
        dosage.Calculate(2, "Кіт", "4");
        WaitText("form-error", "Препарат «Карпрофен» не призначений для виду «Кіт».");
        Assert.False(IsPresent("dose-result"));

        // raised to min: 1 kg × 10 = 10 mg < 25 mg
        dosage.Calculate(1, "Кіт", "1");
        WaitText("dose-result", "25,00 мг");
        WaitText("dose-adjust-note", "Дозу піднято до мінімальної (25,00 мг).");
        Assert.False(IsPresent("form-error"));
        Pass();
    }
}
