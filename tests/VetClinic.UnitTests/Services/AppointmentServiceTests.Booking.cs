using Moq;
using VetClinic.Web.Models;
using VetClinic.Web.Services;
using VetClinic.Web.Services.Exceptions;
using static VetClinic.UnitTests.TestData.TestData;

namespace VetClinic.UnitTests.Services;

public partial class AppointmentServiceTests
{
    // ---------- F1: time validation ----------

    /// <summary>
    /// UT-01. Коректний запит на 02.03.2027 10:00 (30 хв, консультація) створює запис зі статусом
    /// «Заплановано» і орієнтовною ціною з сервісу ціноутворення (640,00) з урахуванням 2 завершених візитів власника.
    /// </summary>
    [Fact]
    public async Task BookAsync_ValidRequest_AddsScheduledAppointmentWithEstimatedPrice()
    {
        // Arrange
        _appointments.Setup(r => r.CountCompletedForOwnerAsync(OwnerId)).ReturnsAsync(2);
        _pricing.Setup(p => p.CalculatePrice(AppointmentType.Consultation, 30, false, 2))
            .Returns(new PriceBreakdown(500m, 0m, 0m, 500m, 0m, 640.00m));
        var sut = CreateSut();
        var request = Booking(OnDefaultDate(10));

        // Act
        var result = await sut.BookAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppointmentStatus.Scheduled, result.Status);
        Assert.Equal(640.00m, result.EstimatedPrice);
        _pricing.Verify(p => p.CalculatePrice(AppointmentType.Consultation, 30, false, 2), Times.Once);
        _appointments.Verify(r => r.AddAsync(It.Is<Appointment>(a =>
            a.Status == AppointmentStatus.Scheduled && a.VeterinarianId == VetId &&
            a.EstimatedPrice == 640m && a.FinalPrice == null)), Times.Once);
    }

    /// <summary>
    /// UT-02. Межа «поточний момент»: запис рівно на поточний час (01.03.2027 08:00) заборонений —
    /// очікується APPOINTMENT_IN_PAST і запис не зберігається.
    /// </summary>
    [Fact]
    public async Task BookAsync_StartEqualsNow_ThrowsInPast()
    {
        // Arrange
        var sut = CreateSut();
        var request = Booking(Now);

        // Act
        Func<Task> act = () => sut.BookAsync(request);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("APPOINTMENT_IN_PAST", ex.Code);
        _appointments.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Never);
    }

    /// <summary>
    /// UT-03. Межа горизонту бронювання: запис рівно на 60-й день (30.04.2027, пт, 10:00) дозволений і зберігається один раз.
    /// </summary>
    [Fact]
    public async Task BookAsync_StartExactly60DaysAhead_Succeeds()
    {
        // Arrange
        var sut = CreateSut();
        var request = Booking(At("2027-04-30T10:00"));

        // Act
        var result = await sut.BookAsync(request);

        // Assert
        Assert.NotNull(result);
        _appointments.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Once);
    }

    /// <summary>
    /// UT-04. Межа горизонту бронювання: 61-й день (01.05.2027) заборонений — повідомлення
    /// «Запис можливий не більше ніж на 60 днів наперед.».
    /// </summary>
    [Fact]
    public async Task BookAsync_Start61DaysAhead_ThrowsTooFar()
    {
        // Arrange
        var sut = CreateSut();
        var request = Booking(At("2027-05-01T10:00"));

        // Act
        Func<Task> act = () => sut.BookAsync(request);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("Запис можливий не більше ніж на 60 днів наперед.", ex.Message);
    }

    /// <summary>
    /// UT-05. Межі робочих годин (09:00 початок, 17:00 кінець) і тривалості (15 та 120 хв) включно:
    /// запис створюється і закінчується не пізніше 17:00.
    /// </summary>
    [Theory]
    [InlineData("2027-03-02T09:00", 30)]
    [InlineData("2027-03-02T16:30", 30)]
    [InlineData("2027-03-02T10:00", 15)]
    [InlineData("2027-03-02T10:00", 120)]
    public async Task BookAsync_FitsWorkingHoursAndDurationLimits_Succeeds(string start, int duration)
    {
        // Arrange
        var sut = CreateSut();
        var request = Booking(At(start), duration);

        // Act
        var result = await sut.BookAsync(request);

        // Assert
        Assert.True(result.EndTime.TimeOfDay <= new TimeSpan(17, 0, 0));
        _appointments.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Once);
    }

    /// <summary>
    /// UT-06. Запис, що виходить за робочі години лікаря (починається до 09:00 або закінчується після 17:00),
    /// відхиляється з повідомленням, що містить години «09:00–17:00».
    /// </summary>
    [Theory]
    [InlineData("2027-03-02T08:45", 30)]
    [InlineData("2027-03-02T16:45", 30)]
    [InlineData("2027-03-02T17:00", 15)]
    public async Task BookAsync_OutsideWorkingHours_ThrowsWithHoursInMessage(string start, int duration)
    {
        // Arrange
        var sut = CreateSut();
        var request = Booking(At(start), duration);

        // Act
        Func<Task> act = () => sut.BookAsync(request);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("OUTSIDE_WORKING_HOURS", ex.Code);
        Assert.Contains("09:00–17:00", ex.Message);
    }

    /// <summary>
    /// UT-07. Запис на неробочий день лікаря (субота 06.03.2027) відхиляється кодом VET_NOT_WORKING_DAY,
    /// і записи тварини з репозиторію не запитуються.
    /// </summary>
    [Fact]
    public async Task BookAsync_VetDayOff_ThrowsAndSkipsRepositoryQueries()
    {
        // Arrange
        var sut = CreateSut();
        var request = Booking(At("2027-03-06T10:00"));

        // Act
        Func<Task> act = () => sut.BookAsync(request);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("VET_NOT_WORKING_DAY", ex.Code);
        _appointments.Verify(r => r.GetByPetAsync(It.IsAny<int>()), Times.Never);
    }

    /// <summary>
    /// UT-08. Недопустима тривалість (0, 10, 20 — не кратна 15, 135 — більше 120) відхиляється
    /// кодом APPOINTMENT_INVALID_DURATION.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(135)]
    public async Task BookAsync_InvalidDuration_Throws(int duration)
    {
        // Arrange
        var sut = CreateSut();
        var request = Booking(OnDefaultDate(10), duration);

        // Act
        Func<Task> act = () => sut.BookAsync(request);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("APPOINTMENT_INVALID_DURATION", ex.Code);
    }

    /// <summary>
    /// UT-09. Час початку, не вирівняний на 15 хв (10:10) або з ненульовими секундами (10:00:30),
    /// відхиляється кодом APPOINTMENT_SLOT_NOT_ALIGNED.
    /// </summary>
    [Theory]
    [InlineData("2027-03-02T10:10:00")]
    [InlineData("2027-03-02T10:00:30")]
    public async Task BookAsync_StartNotAlignedTo15Minutes_Throws(string start)
    {
        // Arrange
        var sut = CreateSut();
        var request = Booking(At(start));

        // Act
        Func<Task> act = () => sut.BookAsync(request);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("APPOINTMENT_SLOT_NOT_ALIGNED", ex.Code);
    }

    /// <summary>
    /// UT-10. Якщо тварину не знайдено, кидається NotFoundException «Тварину не знайдено.»,
    /// а лікар у репозиторії навіть не шукається.
    /// </summary>
    [Fact]
    public async Task BookAsync_PetNotFound_ThrowsNotFoundAndSkipsVetLookup()
    {
        // Arrange
        _pets.Setup(r => r.GetByIdAsync(PetId)).ReturnsAsync((Pet?)null);
        var sut = CreateSut();
        var request = Booking(OnDefaultDate(10));

        // Act
        Func<Task> act = () => sut.BookAsync(request);

        // Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal("Тварину не знайдено.", ex.Message);
        _vets.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    // ---------- F2: overlaps ----------

    /// <summary>
    /// UT-11. Новий запис 10:15 перетинається з запланованим записом лікаря 10:00–10:30 —
    /// очікується «Лікар уже має запис на цей час.» і запис не зберігається.
    /// </summary>
    [Fact]
    public async Task BookAsync_OverlapsScheduledOfSameVet_ThrowsVetSlotTaken()
    {
        // Arrange
        SetupVetDay(DefaultDate, Appointment(100, OnDefaultDate(10), petId: 77));
        var sut = CreateSut();
        var request = Booking(OnDefaultDate(10, 15));

        // Act
        Func<Task> act = () => sut.BookAsync(request);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("Лікар уже має запис на цей час.", ex.Message);
        _appointments.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Never);
    }

    /// <summary>
    /// UT-12. Дотик інтервалів дозволений з обох боків: існує 10:00–10:30, новий 10:30–11:00 або 09:30–10:00
    /// створюється; розклад лікаря на 02.03.2027 запитується рівно один раз.
    /// </summary>
    [Theory]
    [InlineData("2027-03-02T10:30")]
    [InlineData("2027-03-02T09:30")]
    public async Task BookAsync_TouchesExistingAppointment_Succeeds(string start)
    {
        // Arrange
        SetupVetDay(DefaultDate, Appointment(100, OnDefaultDate(10), petId: 77));
        var sut = CreateSut();
        var request = Booking(At(start));

        // Act
        var result = await sut.BookAsync(request);

        // Assert
        Assert.NotNull(result);
        _appointments.Verify(r => r.GetForVeterinarianOnDateAsync(VetId, new DateOnly(2027, 3, 2)), Times.Exactly(1));
    }

    /// <summary>
    /// UT-13. Скасований запис або неявка на тому самому часі не блокують слот — новий запис зберігається.
    /// </summary>
    [Theory]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.NoShow)]
    public async Task BookAsync_SlotHeldByInactiveAppointment_Succeeds(AppointmentStatus status)
    {
        // Arrange
        SetupVetDay(DefaultDate, Appointment(100, OnDefaultDate(10), status, petId: 77));
        var sut = CreateSut();
        var request = Booking(OnDefaultDate(10));

        // Act
        await sut.BookAsync(request);

        // Assert
        _appointments.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.AtLeastOnce);
    }

    /// <summary>
    /// UT-14. Тварина вже записана на 10:00 до іншого лікаря (Id 2) — запис до лікаря 10 на той самий час
    /// відхиляється кодом PET_SLOT_TAKEN.
    /// </summary>
    [Fact]
    public async Task BookAsync_PetBusyWithAnotherVet_ThrowsPetSlotTaken()
    {
        // Arrange
        SetupPetAppointments(Appointment(100, OnDefaultDate(10), vetId: OtherVetId));
        var sut = CreateSut();
        var request = Booking(OnDefaultDate(10));

        // Act
        Func<Task> act = () => sut.BookAsync(request);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("PET_SLOT_TAKEN", ex.Code);
    }

    // ---------- F3: active limit ----------

    /// <summary>
    /// UT-15. Межа ліміту: тварина з 2 активними записами може отримати 3-й;
    /// записи тварини запитуються не більше одного разу.
    /// </summary>
    [Fact]
    public async Task BookAsync_PetHasTwoActive_AllowsThird()
    {
        // Arrange
        SetupPetAppointments(
            Appointment(101, At("2027-03-04T10:00")),
            Appointment(102, At("2027-03-05T10:00")));
        var sut = CreateSut();
        var request = Booking(OnDefaultDate(10));

        // Act
        var result = await sut.BookAsync(request);

        // Assert
        Assert.NotNull(result);
        _appointments.Verify(r => r.GetByPetAsync(PetId), Times.AtMost(1));
    }

    /// <summary>
    /// UT-16. Межа ліміту: тварина з 3 активними записами не може записатися вчетверте —
    /// «Тварина вже має 3 активні записи — це максимум.», запис не зберігається.
    /// </summary>
    [Fact]
    public async Task BookAsync_PetHasThreeActive_ThrowsLimit()
    {
        // Arrange
        SetupPetAppointments(
            Appointment(101, At("2027-03-04T10:00")),
            Appointment(102, At("2027-03-05T10:00")),
            Appointment(103, At("2027-03-08T10:00")));
        var sut = CreateSut();
        var request = Booking(OnDefaultDate(10));

        // Act
        Func<Task> act = () => sut.BookAsync(request);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("Тварина вже має 3 активні записи — це максимум.", ex.Message);
        _appointments.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Never);
    }

    /// <summary>
    /// UT-17. Скасовані, завершені та заплановані в минулому записи не є активними — список активних порожній.
    /// </summary>
    [Fact]
    public async Task GetActiveForPetAsync_OnlyCancelledCompletedOrPast_ReturnsEmpty()
    {
        // Arrange
        SetupPetAppointments(
            Appointment(101, At("2027-03-04T10:00"), AppointmentStatus.Cancelled),
            Appointment(102, At("2027-02-20T10:00"), AppointmentStatus.Completed),
            Appointment(103, At("2027-02-25T10:00")));
        var sut = CreateSut();

        // Act
        var result = await sut.GetActiveForPetAsync(PetId);

        // Assert
        Assert.Empty(result);
    }

    /// <summary>
    /// UT-18. Із 4 записів різних статусів повертаються лише 2 майбутні заплановані, без скасованого.
    /// </summary>
    [Fact]
    public async Task GetActiveForPetAsync_MixedStatuses_ReturnsOnlyFutureScheduled()
    {
        // Arrange
        var active1 = Appointment(101, At("2027-03-04T10:00"));
        var active2 = Appointment(102, At("2027-03-02T10:00"));
        var cancelled = Appointment(103, At("2027-03-03T10:00"), AppointmentStatus.Cancelled);
        var past = Appointment(104, At("2027-02-25T10:00"));
        SetupPetAppointments(active1, cancelled, past, active2);
        var sut = CreateSut();

        // Act
        var result = await sut.GetActiveForPetAsync(PetId);

        // Assert
        Assert.NotEmpty(result);
        Assert.Contains(active1, result);
        Assert.DoesNotContain(cancelled, result);
        Assert.Equal(2, result.Count);
    }

    // ---------- additional cases (UT-56+) ----------

    /// <summary>
    /// UT-56. Примітка обрізається від пробілів, а примітка лише з пробілів зберігається як null;
    /// створений запис має CreatedAt = поточний час і CompletedVisitsBefore = null.
    /// </summary>
    [Theory]
    [InlineData("  Огляд лапи  ", "Огляд лапи")]
    [InlineData("   ", null)]
    [InlineData("", null)]
    public async Task BookAsync_NotesWithSurroundingSpaces_StoresTrimmedOrNull(string notes, string? expected)
    {
        // Arrange
        var sut = CreateSut();
        var request = Booking(OnDefaultDate(10), notes: notes);

        // Act
        var result = await sut.BookAsync(request);

        // Assert
        Assert.Equal(expected, result.Notes);
        Assert.Equal(Now, result.CreatedAt);
        Assert.Null(result.CompletedVisitsBefore);
        _appointments.Verify(r => r.AddAsync(It.Is<Appointment>(a => a.Notes == expected)), Times.Once);
    }

    /// <summary>
    /// UT-57. Неіснуючий лікар: кидається NotFoundException «Лікаря не знайдено.», записи тварини не запитуються,
    /// запис не зберігається.
    /// </summary>
    [Fact]
    public async Task BookAsync_VetNotFound_ThrowsNotFoundAndDoesNotAdd()
    {
        // Arrange
        _vets.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Veterinarian?)null);
        var sut = CreateSut();
        var request = Booking(OnDefaultDate(10), vetId: 99);

        // Act
        Func<Task> act = () => sut.BookAsync(request);

        // Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal("Лікаря не знайдено.", ex.Message);
        _appointments.Verify(r => r.GetByPetAsync(It.IsAny<int>()), Times.Never);
        _appointments.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Never);
    }

    /// <summary>
    /// UT-58. Повідомлення про робочі години підставляє години саме цього лікаря (10:00–18:00), а не 09:00–17:00:
    /// запис 17:45 на 30 хв до лікаря, що працює до 18:00, відхиляється.
    /// </summary>
    [Fact]
    public async Task BookAsync_OutsideHoursOfVetWithOtherSchedule_MessageUsesVetHours()
    {
        // Arrange
        _vets.Setup(r => r.GetByIdAsync(VetId)).ReturnsAsync(Vet(startHour: 10, endHour: 18));
        var sut = CreateSut();
        var request = Booking(OnDefaultDate(17, 45));

        // Act
        Func<Task> act = () => sut.BookAsync(request);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("Прийом має повністю вміщатися в робочі години лікаря (10:00–18:00).", ex.Message);
    }

    /// <summary>
    /// UT-59. До ліміту 3 активних записів не враховується запланований запис у минулому:
    /// 2 майбутніх + 1 минулий «Заплановано» — новий запис дозволений.
    /// </summary>
    [Fact]
    public async Task BookAsync_ThirdScheduledIsInPast_DoesNotCountTowardsLimit()
    {
        // Arrange
        SetupPetAppointments(
            Appointment(101, At("2027-03-04T10:00")),
            Appointment(102, At("2027-03-05T10:00")),
            Appointment(103, At("2027-02-26T10:00")));
        var sut = CreateSut();
        var request = Booking(OnDefaultDate(10));

        // Act
        var result = await sut.BookAsync(request);

        // Assert
        Assert.Equal(AppointmentStatus.Scheduled, result.Status);
        _appointments.Verify(r => r.AddAsync(It.IsAny<Appointment>()), Times.Once);
    }

    /// <summary>
    /// UT-60. Порядок перевірок: запит одночасно з недопустимою тривалістю і часом у минулому
    /// відхиляється першою за порядком перевіркою — APPOINTMENT_INVALID_DURATION.
    /// </summary>
    [Fact]
    public async Task BookAsync_InvalidDurationAndPastStart_ReportsDurationFirst()
    {
        // Arrange
        var sut = CreateSut();
        var request = Booking(At("2027-02-26T10:00"), duration: 20);

        // Act
        Func<Task> act = () => sut.BookAsync(request);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("APPOINTMENT_INVALID_DURATION", ex.Code);
        Assert.NotEqual("APPOINTMENT_IN_PAST", ex.Code);
    }
}
