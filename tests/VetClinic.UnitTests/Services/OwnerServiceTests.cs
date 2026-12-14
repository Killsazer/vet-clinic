using Moq;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services;
using VetClinic.Web.Services.Exceptions;
using static VetClinic.UnitTests.TestData.TestData;

namespace VetClinic.UnitTests.Services;

/// <summary>
/// R1–R2 — власники: унікальний телефон, заборона видалення власника з тваринами.
/// </summary>
public class OwnerServiceTests
{
    private const string Phone = "+380501112233";
    private readonly Mock<IOwnerRepository> _owners = new();

    private OwnerService CreateSut() => new(_owners.Object);

    private static Owner NewOwner(int id = OwnerId, string phone = Phone) => new()
    {
        Id = id, FullName = "Ірина Коваленко", Phone = phone, Email = "iryna@example.com"
    };

    /// <summary>
    /// UT-47. Створення власника з телефоном, який уже є в іншого власника, відхиляється (OWNER_PHONE_DUPLICATE)
    /// і нічого не додається.
    /// </summary>
    [Fact]
    public async Task CreateAsync_DuplicatePhone_ThrowsAndDoesNotAdd()
    {
        // Arrange
        _owners.Setup(r => r.GetByPhoneAsync(Phone)).ReturnsAsync(NewOwner(id: 7));
        var sut = CreateSut();
        var owner = NewOwner(id: 0);

        // Act
        Func<Task> act = () => sut.CreateAsync(owner);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("OWNER_PHONE_DUPLICATE", ex.Code);
        _owners.Verify(r => r.AddAsync(It.IsAny<Owner>()), Times.Never);
    }

    /// <summary>
    /// UT-48. Видалення власника, за яким закріплена тварина, заборонене —
    /// «Неможливо видалити власника, за яким закріплені тварини.».
    /// </summary>
    [Fact]
    public async Task DeleteAsync_OwnerWithPets_Throws()
    {
        // Arrange
        var owner = NewOwner();
        owner.Pets = new List<Pet> { Dog() };
        _owners.Setup(r => r.GetByIdAsync(OwnerId)).ReturnsAsync(owner);
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.DeleteAsync(OwnerId);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("Неможливо видалити власника, за яким закріплені тварини.", ex.Message);
        _owners.Verify(r => r.DeleteAsync(It.IsAny<Owner>()), Times.Never);
    }

    // ---------- додаткові випадки (UT-56+) ----------

    /// <summary>
    /// UT-75. Створення власника з унікальним телефоном: власник додається рівно один раз і повертається той самий об'єкт.
    /// </summary>
    [Fact]
    public async Task CreateAsync_UniquePhone_AddsOnce()
    {
        // Arrange
        _owners.Setup(r => r.GetByPhoneAsync(Phone)).ReturnsAsync((Owner?)null);
        var sut = CreateSut();
        var owner = NewOwner(id: 0);

        // Act
        var result = await sut.CreateAsync(owner);

        // Assert
        Assert.Same(owner, result);
        _owners.Verify(r => r.AddAsync(It.Is<Owner>(o => o.Phone == Phone)), Times.Once);
    }

    /// <summary>
    /// UT-76. Редагування власника зі збереженням його ж телефону дозволене: нові ПІБ і email копіюються
    /// в збережений об'єкт, оновлення виконується рівно один раз.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_KeepsOwnPhone_CopiesFieldsToStoredOwner()
    {
        // Arrange
        var stored = NewOwner();
        _owners.Setup(r => r.GetByIdAsync(OwnerId)).ReturnsAsync(stored);
        _owners.Setup(r => r.GetByPhoneAsync(Phone)).ReturnsAsync(stored);
        var sut = CreateSut();
        var edited = new Owner { Id = OwnerId, FullName = "Ірина Коваленко-Шевчук", Phone = Phone, Email = null };

        // Act
        var result = await sut.UpdateAsync(edited);

        // Assert
        Assert.Same(stored, result);
        Assert.Equal("Ірина Коваленко-Шевчук", stored.FullName);
        Assert.Null(stored.Email);
        _owners.Verify(r => r.UpdateAsync(stored), Times.Once);
    }

    /// <summary>
    /// UT-77. Редагування власника з телефоном, що належить іншому власнику, відхиляється текстом
    /// «Власник з таким номером телефону вже існує.», збережений об'єкт не змінюється.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_PhoneOfAnotherOwner_ThrowsAndKeepsStored()
    {
        // Arrange
        var stored = NewOwner();
        _owners.Setup(r => r.GetByIdAsync(OwnerId)).ReturnsAsync(stored);
        _owners.Setup(r => r.GetByPhoneAsync("+380671234567")).ReturnsAsync(NewOwner(id: 7, phone: "+380671234567"));
        var sut = CreateSut();
        var edited = new Owner { Id = OwnerId, FullName = "Ірина", Phone = "+380671234567" };

        // Act
        Func<Task> act = () => sut.UpdateAsync(edited);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("Власник з таким номером телефону вже існує.", ex.Message);
        Assert.Equal(Phone, stored.Phone);
        _owners.Verify(r => r.UpdateAsync(It.IsAny<Owner>()), Times.Never);
    }

    /// <summary>
    /// UT-78. Власник без тварин видаляється рівно один раз — саме той об'єкт, що повернув репозиторій.
    /// </summary>
    [Fact]
    public async Task DeleteAsync_OwnerWithoutPets_DeletesOnce()
    {
        // Arrange
        var owner = NewOwner();
        _owners.Setup(r => r.GetByIdAsync(OwnerId)).ReturnsAsync(owner);
        var sut = CreateSut();

        // Act
        await sut.DeleteAsync(OwnerId);

        // Assert
        _owners.Verify(r => r.DeleteAsync(owner), Times.Once);
    }

    /// <summary>
    /// UT-94. Видалення неіснуючого власника: NotFoundException «Власника не знайдено.», видалення не виконується.
    /// </summary>
    [Fact]
    public async Task DeleteAsync_UnknownOwner_ThrowsNotFound()
    {
        // Arrange
        _owners.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Owner?)null);
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.DeleteAsync(99);

        // Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal("Власника не знайдено.", ex.Message);
        _owners.Verify(r => r.DeleteAsync(It.IsAny<Owner>()), Times.Never);
    }

    /// <summary>
    /// UT-103. Два одночасні запити з однаковим телефоном: перевірка сервісу пройшла, але унікальний індекс
    /// відхилив вставку (DuplicateValueException з репозиторію) — користувач отримує ту саму дружню помилку
    /// OWNER_PHONE_DUPLICATE, а не збій сервера.
    /// </summary>
    [Fact]
    public async Task CreateAsync_UniqueIndexRejectsInsert_ThrowsDuplicatePhone()
    {
        // Arrange
        _owners.Setup(r => r.GetByPhoneAsync(Phone)).ReturnsAsync((Owner?)null);
        _owners.Setup(r => r.AddAsync(It.IsAny<Owner>()))
            .ThrowsAsync(new DuplicateValueException(new InvalidOperationException()));
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.CreateAsync(NewOwner(0));

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("OWNER_PHONE_DUPLICATE", ex.Code);
        Assert.Equal("Власник з таким номером телефону вже існує.", ex.Message);
    }

    /// <summary>
    /// UT-104. Те саме під час редагування: унікальний індекс відхилив оновлення телефону —
    /// повертається OWNER_PHONE_DUPLICATE з тим самим текстом.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_UniqueIndexRejectsUpdate_ThrowsDuplicatePhone()
    {
        // Arrange
        _owners.Setup(r => r.GetByIdAsync(OwnerId)).ReturnsAsync(NewOwner());
        _owners.Setup(r => r.GetByPhoneAsync("+380671234567")).ReturnsAsync((Owner?)null);
        _owners.Setup(r => r.UpdateAsync(It.IsAny<Owner>()))
            .ThrowsAsync(new DuplicateValueException(new InvalidOperationException()));
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.UpdateAsync(NewOwner(phone: "+380671234567"));

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("Власник з таким номером телефону вже існує.", ex.Message);
    }
}
