using System.ComponentModel.DataAnnotations;
using VetClinic.Web.ViewModels;

namespace VetClinic.UnitTests.Validation;

/// <summary>
/// Обмеження довжини ПІБ власника 2–100 символів (SPEC 1.1). Правило задане атрибутами OwnerFormViewModel,
/// тому перевіряється тим самим валідатором атрибутів, що й у MVC; залежностей немає, моки не потрібні.
/// </summary>
public class OwnerFormViewModelTests
{
    private const string LengthError = "ПІБ має містити від 2 до 100 символів.";

    /// <summary>
    /// UT-99. ПІБ, у якому після обрізання пробілів лишається 1 символ (« Я », «   Я», «Я   »), не проходить
    /// перевірку довжини: повідомлення «ПІБ має містити від 2 до 100 символів.» прив'язане до поля FullName.
    /// </summary>
    [Theory]
    [InlineData(" Я ")]
    [InlineData("   Я")]
    [InlineData("Я   ")]
    public void Validate_OneLetterNameWithSpaces_ReturnsLengthError(string fullName)
    {
        // Arrange
        var form = new OwnerFormViewModel { FullName = fullName, Phone = "+380991112200" };
        var results = new List<ValidationResult>();

        // Act
        var valid = Validator.TryValidateObject(form, new ValidationContext(form), results, validateAllProperties: true);

        // Assert
        Assert.False(valid);
        var error = Assert.Single(results);
        Assert.Equal(LengthError, error.ErrorMessage);
        Assert.Contains(nameof(OwnerFormViewModel.FullName), error.MemberNames);
    }

    /// <summary>
    /// UT-100. Межа довжини після обрізання: «  Ян  » (рівно 2 символи без пробілів) проходить перевірку
    /// без жодних помилок.
    /// </summary>
    [Fact]
    public void Validate_TwoLetterNameWithSpaces_IsValid()
    {
        // Arrange
        var form = new OwnerFormViewModel { FullName = "  Ян  ", Phone = "+380991112200" };
        var results = new List<ValidationResult>();

        // Act
        var valid = Validator.TryValidateObject(form, new ValidationContext(form), results, validateAllProperties: true);

        // Assert
        Assert.True(valid);
        Assert.Empty(results);
    }
}
