using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services.Exceptions;

namespace VetClinic.Web.Services;

public class AppointmentService : IAppointmentService
{
    private readonly IAppointmentRepository _appointments;
    private readonly IPetRepository _pets;
    private readonly IVeterinarianRepository _vets;
    private readonly IPricingService _pricing;
    private readonly TimeProvider _time;

    public AppointmentService(IAppointmentRepository appointments, IPetRepository pets,
        IVeterinarianRepository vets, IPricingService pricing, TimeProvider time)
    {
        _appointments = appointments;
        _pets = pets;
        _vets = vets;
        _pricing = pricing;
        _time = time;
    }

    public async Task<Appointment> BookAsync(BookAppointmentRequest request)
    {
        var now = _time.GetClinicNow();

        var pet = await _pets.GetByIdAsync(request.PetId)
                  ?? throw new NotFoundException(Messages.PetNotFound);
        var vet = await _vets.GetByIdAsync(request.VeterinarianId)
                  ?? throw new NotFoundException(Messages.VetNotFound);

        var duration = request.DurationMinutes;
        if (duration < ClinicRules.MinDurationMinutes || duration > ClinicRules.MaxDurationMinutes
            || duration % ClinicRules.SlotStepMinutes != 0)
        {
            throw new BusinessRuleException("APPOINTMENT_INVALID_DURATION",
                $"Тривалість прийому має бути від {ClinicRules.MinDurationMinutes} до {ClinicRules.MaxDurationMinutes} хвилин з кроком {ClinicRules.SlotStepMinutes} хвилин.");
        }

        var start = request.StartTime;
        if (start.Minute % ClinicRules.SlotStepMinutes != 0 || start.Second != 0)
        {
            throw new BusinessRuleException("APPOINTMENT_SLOT_NOT_ALIGNED",
                $"Час початку має бути кратним {ClinicRules.SlotStepMinutes} хвилинам.");
        }

        if (start <= now)
        {
            throw new BusinessRuleException("APPOINTMENT_IN_PAST",
                "Не можна записатися на минулий або поточний час.");
        }

        var startDate = DateOnly.FromDateTime(start);
        if (startDate > DateOnly.FromDateTime(now).AddDays(ClinicRules.BookingHorizonDays))
        {
            throw new BusinessRuleException("APPOINTMENT_TOO_FAR",
                $"Запис можливий не більше ніж на {ClinicRules.BookingHorizonDays} днів наперед.");
        }

        if (!vet.WorksOn(start.DayOfWeek))
        {
            throw new BusinessRuleException("VET_NOT_WORKING_DAY", "Лікар не працює в обраний день.");
        }

        var end = start.AddMinutes(duration);
        var fitsHours = TimeOnly.FromDateTime(start) >= vet.WorkStart
                        && DateOnly.FromDateTime(end) == startDate
                        && TimeOnly.FromDateTime(end) <= vet.WorkEnd;
        if (!fitsHours)
        {
            throw new BusinessRuleException("OUTSIDE_WORKING_HOURS",
                $"Прийом має повністю вміщатися в робочі години лікаря ({UkFormat.TimeRange(vet.WorkStart, vet.WorkEnd)}).");
        }

        var petAppointments = await _appointments.GetByPetAsync(request.PetId);
        var activeCount = petAppointments.Count(a => a.Status == AppointmentStatus.Scheduled && a.StartTime > now);
        if (activeCount >= ClinicRules.MaxActiveAppointmentsPerPet)
        {
            throw new BusinessRuleException("PET_ACTIVE_LIMIT",
                $"Тварина вже має {ClinicRules.MaxActiveAppointmentsPerPet} активні записи — це максимум.");
        }

        var vetAppointments = await _appointments.GetForVeterinarianOnDateAsync(request.VeterinarianId, startDate);
        if (vetAppointments.Any(a => a.Status == AppointmentStatus.Scheduled && Overlaps(start, end, a)))
        {
            throw new BusinessRuleException("VET_SLOT_TAKEN", "Лікар уже має запис на цей час.");
        }

        if (petAppointments.Any(a => a.Status == AppointmentStatus.Scheduled && Overlaps(start, end, a)))
        {
            throw new BusinessRuleException("PET_SLOT_TAKEN", "Тварина вже записана на цей час до іншого лікаря.");
        }

        var completedBefore = await _appointments.CountCompletedForOwnerAsync(pet.OwnerId);
        var price = _pricing.CalculatePrice(request.Type, duration, request.IsUrgent, completedBefore);

        var appointment = new Appointment
        {
            PetId = request.PetId,
            VeterinarianId = request.VeterinarianId,
            StartTime = start,
            DurationMinutes = duration,
            Type = request.Type,
            IsUrgent = request.IsUrgent,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            Status = AppointmentStatus.Scheduled,
            EstimatedPrice = price.Total,
            FinalPrice = null,
            CreatedAt = now
        };

        await _appointments.AddAsync(appointment);
        return appointment;
    }

    private static bool Overlaps(DateTime start, DateTime end, Appointment existing) =>
        start < existing.EndTime && existing.StartTime < end;

    public async Task<IReadOnlyList<Appointment>> GetActiveForPetAsync(int petId)
    {
        var now = _time.GetClinicNow();
        var all = await _appointments.GetByPetAsync(petId);
        return all
            .Where(a => a.Status == AppointmentStatus.Scheduled && a.StartTime > now)
            .OrderBy(a => a.StartTime)
            .ToList();
    }

    public async Task<Appointment> CancelAsync(int appointmentId)
    {
        var appointment = await LoadForTransitionAsync(appointmentId, AppointmentStatus.Cancelled);
        var now = _time.GetClinicNow();

        if (now > appointment.StartTime.AddHours(-ClinicRules.CancelMinHoursBefore))
        {
            throw new BusinessRuleException("CANCEL_TOO_LATE",
                $"Скасувати запис можна не пізніше ніж за {ClinicRules.CancelMinHoursBefore} години до початку.");
        }

        appointment.Status = AppointmentStatus.Cancelled;
        await _appointments.UpdateAsync(appointment);
        return appointment;
    }

    public async Task<Appointment> CompleteAsync(int appointmentId)
    {
        var appointment = await LoadForTransitionAsync(appointmentId, AppointmentStatus.Completed);
        var now = _time.GetClinicNow();

        if (now < appointment.StartTime)
        {
            throw new BusinessRuleException("APPOINTMENT_NOT_STARTED",
                "Прийом ще не розпочався — завершити його неможливо.");
        }

        var ownerId = appointment.Pet?.OwnerId
                      ?? (await _pets.GetByIdAsync(appointment.PetId))?.OwnerId
                      ?? throw new NotFoundException(Messages.PetNotFound);

        var completedBefore = await _appointments.CountCompletedForOwnerAsync(ownerId);
        var price = _pricing.CalculatePrice(appointment.Type, appointment.DurationMinutes, appointment.IsUrgent, completedBefore);

        appointment.FinalPrice = price.Total;
        appointment.Status = AppointmentStatus.Completed;
        await _appointments.UpdateAsync(appointment);
        return appointment;
    }

    public async Task<Appointment> MarkNoShowAsync(int appointmentId)
    {
        var appointment = await LoadForTransitionAsync(appointmentId, AppointmentStatus.NoShow);
        var now = _time.GetClinicNow();

        if (now < appointment.StartTime.AddMinutes(ClinicRules.NoShowGraceMinutes))
        {
            throw new BusinessRuleException("NO_SHOW_TOO_EARLY",
                $"Позначити неявку можна не раніше ніж через {ClinicRules.NoShowGraceMinutes} хвилин після початку.");
        }

        appointment.Status = AppointmentStatus.NoShow;
        await _appointments.UpdateAsync(appointment);
        return appointment;
    }

    private async Task<Appointment> LoadForTransitionAsync(int appointmentId, AppointmentStatus target)
    {
        var appointment = await _appointments.GetByIdAsync(appointmentId)
                          ?? throw new NotFoundException(Messages.AppointmentNotFound);

        if (appointment.Status != AppointmentStatus.Scheduled)
        {
            throw new BusinessRuleException("INVALID_STATUS_TRANSITION",
                $"Неможливо змінити статус «{UkLabels.Of(appointment.Status)}» на «{UkLabels.Of(target)}».");
        }

        return appointment;
    }

    public async Task<DaySchedule> GetDayScheduleAsync(int vetId, DateOnly date)
    {
        var vet = await _vets.GetByIdAsync(vetId) ?? throw new NotFoundException(Messages.VetNotFound);

        if (!vet.WorksOn(date.DayOfWeek))
        {
            return new DaySchedule(vet, date, false, Array.Empty<Appointment>(), 0, 0);
        }

        var appointments = (await _appointments.GetForVeterinarianOnDateAsync(vetId, date))
            .OrderBy(a => a.StartTime)
            .ToList();

        var booked = appointments
            .Where(a => a.Status is AppointmentStatus.Scheduled or AppointmentStatus.Completed)
            .Sum(a => a.DurationMinutes);
        var working = (int)(vet.WorkEnd - vet.WorkStart).TotalMinutes;

        return new DaySchedule(vet, date, true, appointments, booked, working);
    }

    public async Task<Appointment> GetByIdAsync(int appointmentId) =>
        await _appointments.GetByIdAsync(appointmentId)
        ?? throw new NotFoundException(Messages.AppointmentNotFound);

    public Task<IReadOnlyList<Appointment>> GetByPetAsync(int petId) => _appointments.GetByPetAsync(petId);

    public Task<IReadOnlyList<Appointment>> SearchAsync(AppointmentStatus? status, int? vetId, DateOnly? date) =>
        _appointments.SearchAsync(status, vetId, date);

    public Task<int> CountCompletedForOwnerAsync(int ownerId) => _appointments.CountCompletedForOwnerAsync(ownerId);

    public PriceBreakdown? GetFinalBreakdown(Appointment appointment)
    {
        if (appointment.Status != AppointmentStatus.Completed || appointment.FinalPrice is null)
        {
            return null;
        }

        // The loyalty discount is the only input not stored with the appointment; it is either applied or not.
        var regular = _pricing.CalculatePrice(appointment.Type, appointment.DurationMinutes, appointment.IsUrgent, 0);
        if (regular.Total == appointment.FinalPrice.Value)
        {
            return regular;
        }

        return _pricing.CalculatePrice(appointment.Type, appointment.DurationMinutes, appointment.IsUrgent,
            ClinicRules.LoyaltyMinCompletedVisits);
    }
}
