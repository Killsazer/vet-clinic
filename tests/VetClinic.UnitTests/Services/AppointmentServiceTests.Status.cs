using Moq;
using VetClinic.Web.Models;
using VetClinic.Web.Services;
using VetClinic.Web.Services.Exceptions;
using static VetClinic.UnitTests.TestData.TestData;

namespace VetClinic.UnitTests.Services;

public partial class AppointmentServiceTests
{
    /// <summary>
    /// UT-19. Межа скасування: рівно за 2 години до початку (початок 10:00, зараз 08:00) скасування дозволене,
    /// статус стає «Скасовано» і зберігається один раз.
    /// </summary>
    [Fact]
    public async Task CancelAsync_ExactlyTwoHoursBefore_SetsCancelled()
    {
        // Arrange
        SetupAppointment(Appointment(200, At("2027-03-01T10:00")));
        var sut = CreateSut();

        // Act
        var result = await sut.CancelAsync(200);

        // Assert
        Assert.Equal(AppointmentStatus.Cancelled, result.Status);
        _appointments.Verify(r => r.UpdateAsync(It.Is<Appointment>(a => a.Status == AppointmentStatus.Cancelled)), Times.Once);
    }

    /// <summary>
    /// UT-20. Межа скасування: за 1 год 59 хв до початку (початок 09:59) скасування заборонене —
    /// «Скасувати запис можна не пізніше ніж за 2 години до початку.», збереження не відбувається.
    /// </summary>
    [Fact]
    public async Task CancelAsync_LessThanTwoHoursBefore_ThrowsTooLate()
    {
        // Arrange
        SetupAppointment(Appointment(200, At("2027-03-01T09:59")));
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.CancelAsync(200);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("Скасувати запис можна не пізніше ніж за 2 години до початку.", ex.Message);
        _appointments.Verify(r => r.UpdateAsync(It.IsAny<Appointment>()), Times.Never);
    }

    /// <summary>
    /// UT-21. Завершити запис, що вже має фінальний статус (завершено, скасовано, неявка), неможливо —
    /// код INVALID_STATUS_TRANSITION.
    /// </summary>
    [Theory]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.NoShow)]
    public async Task CompleteAsync_FromFinalStatus_ThrowsInvalidTransition(AppointmentStatus status)
    {
        // Arrange
        SetupAppointment(Appointment(200, At("2027-03-01T07:00"), status));
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.CompleteAsync(200);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("INVALID_STATUS_TRANSITION", ex.Code);
    }

    /// <summary>
    /// UT-22. Межа завершення: рівно в момент початку (08:00) прийом можна завершити; фінальна ціна (777,00)
    /// береться з сервісу ціноутворення, кількість завершених візитів власника запитується рівно один раз,
    /// а завершений запис зберігається рівно один раз.
    /// </summary>
    [Fact]
    public async Task CompleteAsync_AtStartTime_SetsCompletedAndPriceFromPricingService()
    {
        // Arrange
        SetupAppointment(Appointment(200, Now));
        _appointments.Setup(r => r.CountCompletedForOwnerAsync(OwnerId)).ReturnsAsync(0);
        _pricing.Setup(p => p.CalculatePrice(AppointmentType.Consultation, 30, false, 0))
            .Returns(new PriceBreakdown(500m, 0m, 0m, 500m, 0m, 777.00m));
        var sut = CreateSut();

        // Act
        var result = await sut.CompleteAsync(200);

        // Assert
        Assert.Equal(AppointmentStatus.Completed, result.Status);
        Assert.NotNull(result.FinalPrice);
        Assert.Equal(777.00m, result.FinalPrice);
        _pricing.Verify(p => p.CalculatePrice(AppointmentType.Consultation, 30, false, 0), Times.Once);
        _appointments.Verify(r => r.CountCompletedForOwnerAsync(It.IsAny<int>()), Times.Exactly(1));
        _appointments.Verify(r => r.UpdateAsync(It.Is<Appointment>(a =>
            a.Status == AppointmentStatus.Completed && a.FinalPrice == 777.00m)), Times.Once);
    }

    /// <summary>
    /// UT-23. Межа завершення: за хвилину до початку (початок 08:01) завершити неможливо;
    /// запис лишається «Заплановано», фінальна ціна не встановлюється.
    /// </summary>
    [Fact]
    public async Task CompleteAsync_OneMinuteBeforeStart_ThrowsAndKeepsPriceEmpty()
    {
        // Arrange
        var appointment = Appointment(200, At("2027-03-01T08:01"));
        SetupAppointment(appointment);
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.CompleteAsync(200);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("APPOINTMENT_NOT_STARTED", ex.Code);
        Assert.Null(appointment.FinalPrice);
        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
    }

    /// <summary>
    /// UT-24. Межа неявки: рівно через 15 хв після початку (початок 07:45) можна позначити неявку,
    /// зміна зберігається один раз.
    /// </summary>
    [Fact]
    public async Task MarkNoShowAsync_Exactly15MinutesAfterStart_SetsNoShow()
    {
        // Arrange
        SetupAppointment(Appointment(200, At("2027-03-01T07:45")));
        var sut = CreateSut();

        // Act
        var result = await sut.MarkNoShowAsync(200);

        // Assert
        Assert.Equal(AppointmentStatus.NoShow, result.Status);
        _appointments.Verify(r => r.UpdateAsync(It.IsAny<Appointment>()), Times.Once);
    }

    /// <summary>
    /// UT-25. Межа неявки: через 14 хв після початку (початок 07:46) неявку позначити не можна —
    /// код NO_SHOW_TOO_EARLY, збереження не відбувається.
    /// </summary>
    [Fact]
    public async Task MarkNoShowAsync_14MinutesAfterStart_Throws()
    {
        // Arrange
        SetupAppointment(Appointment(200, At("2027-03-01T07:46")));
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.MarkNoShowAsync(200);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("NO_SHOW_TOO_EARLY", ex.Code);
        _appointments.Verify(r => r.UpdateAsync(It.IsAny<Appointment>()), Times.Never);
    }

    // ---------- додаткові випадки (UT-56+) ----------

    /// <summary>
    /// UT-61. Скасування вже завершеного запису: точний текст «Неможливо змінити статус «Завершено» на «Скасовано».»,
    /// статус запису не змінюється і збереження не відбувається.
    /// </summary>
    [Fact]
    public async Task CancelAsync_CompletedAppointment_ThrowsWithStatusLabelsAndKeepsStatus()
    {
        // Arrange
        var appointment = Appointment(200, At("2027-03-05T10:00"), AppointmentStatus.Completed);
        SetupAppointment(appointment);
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.CancelAsync(200);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("Неможливо змінити статус «Завершено» на «Скасовано».", ex.Message);
        Assert.Equal(AppointmentStatus.Completed, appointment.Status);
        _appointments.Verify(r => r.UpdateAsync(It.IsAny<Appointment>()), Times.Never);
    }

    /// <summary>
    /// UT-62. Дії над неіснуючим записом (скасування, завершення, неявка) кидають NotFoundException «Запис не знайдено.»
    /// без збереження.
    /// </summary>
    [Theory]
    [InlineData("cancel")]
    [InlineData("complete")]
    [InlineData("noshow")]
    public async Task StatusChange_UnknownAppointment_ThrowsNotFound(string action)
    {
        // Arrange
        _appointments.Setup(r => r.GetByIdAsync(404)).ReturnsAsync((Appointment?)null);
        var sut = CreateSut();

        // Act
        Func<Task> act = action switch
        {
            "cancel" => () => sut.CancelAsync(404),
            "complete" => () => sut.CompleteAsync(404),
            _ => () => sut.MarkNoShowAsync(404)
        };

        // Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal("Запис не знайдено.", ex.Message);
        _appointments.Verify(r => r.UpdateAsync(It.IsAny<Appointment>()), Times.Never);
    }

    /// <summary>
    /// UT-63. Завершення для постійного клієнта фіксує кількість завершених візитів власника до цього (4)
    /// у CompletedVisitsBefore; фінальна ціна перераховується (450,00), а не копіюється з орієнтовної (500,00).
    /// </summary>
    [Fact]
    public async Task CompleteAsync_LoyalOwner_StoresVisitCountAndRecalculatedPrice()
    {
        // Arrange
        var appointment = Appointment(200, At("2027-03-01T07:30"));
        SetupAppointment(appointment);
        _appointments.Setup(r => r.CountCompletedForOwnerAsync(OwnerId)).ReturnsAsync(4);
        _pricing.Setup(p => p.CalculatePrice(AppointmentType.Consultation, 30, false, 4))
            .Returns(new PriceBreakdown(500m, 0m, 0m, 500m, 50m, 450m));
        var sut = CreateSut();

        // Act
        var result = await sut.CompleteAsync(200);

        // Assert
        Assert.Equal(4, result.CompletedVisitsBefore);
        Assert.NotEqual(result.EstimatedPrice, result.FinalPrice);
        _appointments.Verify(r => r.UpdateAsync(It.Is<Appointment>(a =>
            a.CompletedVisitsBefore == 4 && a.FinalPrice == 450m)), Times.Once);
    }

    /// <summary>
    /// UT-87. Розбивка завершеного запису будується зі збереженої кількості візитів (CompletedVisitsBefore = 4),
    /// без звернення до репозиторію за поточною кількістю.
    /// </summary>
    [Fact]
    public void GetFinalBreakdown_CompletedAppointment_UsesStoredVisitCount()
    {
        // Arrange
        var completed = Appointment(200, At("2027-02-20T10:00"), AppointmentStatus.Completed);
        completed.CompletedVisitsBefore = 4;
        completed.FinalPrice = 450m;
        var loyalPrice = new PriceBreakdown(500m, 0m, 0m, 500m, 50m, 450m);
        _pricing.Setup(p => p.CalculatePrice(AppointmentType.Consultation, 30, false, 4)).Returns(loyalPrice);
        var sut = CreateSut();

        // Act
        var result = sut.GetFinalBreakdown(completed);

        // Assert
        Assert.Equal(loyalPrice, result);
        _pricing.Verify(p => p.CalculatePrice(AppointmentType.Consultation, 30, false, 4), Times.Once);
        _appointments.Verify(r => r.CountCompletedForOwnerAsync(It.IsAny<int>()), Times.Never);
    }

    /// <summary>
    /// UT-88. Для незавершеного (запланованого) запису фінальної розбивки немає — повертається null,
    /// сервіс ціноутворення не викликається.
    /// </summary>
    [Fact]
    public void GetFinalBreakdown_ScheduledAppointment_ReturnsNull()
    {
        // Arrange
        var scheduled = Appointment(201, At("2027-03-02T10:00"));
        var sut = CreateSut();

        // Act
        var result = sut.GetFinalBreakdown(scheduled);

        // Assert
        Assert.Null(result);
        _pricing.Verify(p => p.CalculatePrice(It.IsAny<AppointmentType>(), It.IsAny<int>(),
            It.IsAny<bool>(), It.IsAny<int>()), Times.Never);
    }

    /// <summary>
    /// UT-89. Позначити неявку можна лише для запланованого запису: із завершеного, скасованого чи вже «Неявка»
    /// (навіть через годину після початку) — INVALID_STATUS_TRANSITION, статус не змінюється, збереження немає.
    /// </summary>
    [Theory]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.NoShow)]
    public async Task MarkNoShowAsync_FromFinalStatus_ThrowsInvalidTransition(AppointmentStatus status)
    {
        // Arrange
        var appointment = Appointment(200, At("2027-03-01T07:00"), status);
        SetupAppointment(appointment);
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.MarkNoShowAsync(200);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("INVALID_STATUS_TRANSITION", ex.Code);
        Assert.Equal(status, appointment.Status);
        _appointments.Verify(r => r.UpdateAsync(It.IsAny<Appointment>()), Times.Never);
    }
}
