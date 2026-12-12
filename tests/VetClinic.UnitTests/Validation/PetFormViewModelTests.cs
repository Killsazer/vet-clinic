using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetClinic.Web.ViewModels;

namespace VetClinic.UnitTests.Validation;

/// <summary>
/// Обмеження ваги тварини 0,1–100 кг (SPEC 1.2). Правило живе не в сервісі, а в PetFormViewModel.TryParse,
/// тому межі перевіряються тут; залежностей у ViewModel немає, моки не потрібні.
/// </summary>
public class PetFormViewModelTests
{
    private const string OutOfRange = "Вага має бути від 0,1 до 100 кг.";

    /// <summary>
    /// UT-95. Межі ваги тварини включно: 0,1 і 100 кг (а також «4.5» з крапкою) приймаються без помилок
    /// і перетворюються в decimal.
    /// </summary>
    [Theory]
    [InlineData("0,1", 0.1)]
    [InlineData("100", 100.0)]
    [InlineData("4.5", 4.5)]
    public void TryParse_WeightWithinLimits_ReturnsTrueAndParsedWeight(string weight, double expected)
    {
        // Arrange
        var form = new PetFormViewModel { Weight = weight };
        var modelState = new ModelStateDictionary();

        // Act
        var ok = form.TryParse(modelState, out _, out var weightKg);

        // Assert
        Assert.True(ok);
        Assert.Equal((decimal)expected, weightKg);
        Assert.Empty(modelState);
    }

    /// <summary>
    /// UT-96. Вага поза межами (0,09; 100,01; 0) відхиляється з повідомленням «Вага має бути від 0,1 до 100 кг.»
    /// під полем ваги.
    /// </summary>
    [Theory]
    [InlineData("0,09")]
    [InlineData("100,01")]
    [InlineData("0")]
    public void TryParse_WeightOutsideLimits_AddsRangeError(string weight)
    {
        // Arrange
        var form = new PetFormViewModel { Weight = weight };
        var modelState = new ModelStateDictionary();

        // Act
        var ok = form.TryParse(modelState, out _, out _);

        // Assert
        Assert.False(ok);
        var errors = modelState[nameof(PetFormViewModel.Weight)]!.Errors.Select(e => e.ErrorMessage);
        Assert.Contains(OutOfRange, errors);
    }
}
