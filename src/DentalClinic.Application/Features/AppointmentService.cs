using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Domain.Entities;
using DentalClinic.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Application.Features;

public interface IAppointmentService
{
    Task<PagedResult<AppointmentDto>> GetAllAsync(
        PaginationParams pagination,
        DateTime? fromUtc,
        DateTime? toUtc,
        Guid? doctorId,
        Guid? patientId,
        AppointmentStatus? status,
        CancellationToken cancellationToken = default);

    Task<AppointmentDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AppointmentDto> CreateAsync(CreateAppointmentRequestDto request, CancellationToken cancellationToken = default);
    Task<AppointmentDto> RescheduleAsync(Guid id, RescheduleAppointmentRequestDto request, CancellationToken cancellationToken = default);
    Task<AppointmentDto> UpdateStatusAsync(Guid id, UpdateAppointmentStatusRequestDto request, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid id, string? reason, byte[] rowVersion, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppointmentReminderDto>> GetUpcomingRemindersAsync(int hoursAhead = 24, CancellationToken cancellationToken = default);
}

public sealed class AppointmentService : IAppointmentService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditService _audit;

    public AppointmentService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock,
        IAuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
    }

    public async Task<PagedResult<AppointmentDto>> GetAllAsync(
        PaginationParams pagination,
        DateTime? fromUtc,
        DateTime? toUtc,
        Guid? doctorId,
        Guid? patientId,
        AppointmentStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Appointments.AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .AsQueryable();

        if (_currentUser.IsInRole(ClinicRoles.Doctor) && _currentUser.DoctorId.HasValue)
        {
            query = query.Where(a => a.DoctorId == _currentUser.DoctorId.Value);
        }
        else if (doctorId.HasValue)
        {
            query = query.Where(a => a.DoctorId == doctorId.Value);
        }

        if (patientId.HasValue)
        {
            query = query.Where(a => a.PatientId == patientId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        if (fromUtc.HasValue)
        {
            query = query.Where(a => a.EndTimeUtc >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            query = query.Where(a => a.StartTimeUtc <= toUtc.Value);
        }

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim();
            query = query.Where(a => a.Patient.FullName.Contains(term) || a.Patient.Phone.Contains(term) || a.Doctor.FullName.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        query = pagination.IsDescending
            ? query.OrderByDescending(a => a.StartTimeUtc)
            : query.OrderBy(a => a.StartTimeUtc);

        var items = await query
            .Skip((pagination.NormalizedPageNumber - 1) * pagination.NormalizedPageSize)
            .Take(pagination.NormalizedPageSize)
            .Select(a => new AppointmentDto(
                a.Id, a.PatientId, a.Patient.PatientCode, a.Patient.FullName, a.Patient.Phone,
                a.DoctorId, a.Doctor.FullName, a.Doctor.Specialization,
                a.StartTimeUtc, a.EndTimeUtc, a.DurationMinutes, a.Status,
                a.Reason, a.Notes, a.CancellationReason, a.RowVersion))
            .ToListAsync(cancellationToken);

        return new PagedResult<AppointmentDto>(items, pagination.NormalizedPageNumber, pagination.NormalizedPageSize, totalCount);
    }

    public async Task<AppointmentDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var apt = await _db.Appointments.AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Appointment), id);

        if (_currentUser.IsInRole(ClinicRoles.Doctor) && _currentUser.DoctorId != apt.DoctorId)
        {
            throw new ForbiddenAccessException("Doctors can only view their own appointments.");
        }

        return MapDto(apt);
    }

    public async Task<AppointmentDto> CreateAsync(CreateAppointmentRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.DurationMinutes is < 10 or > 240)
        {
            throw new BusinessRuleException("Appointment duration must be between 10 and 240 minutes.");
        }

        var startUtc = DateTime.SpecifyKind(request.StartTimeUtc, DateTimeKind.Utc);
        var endUtc = startUtc.AddMinutes(request.DurationMinutes);

        if (startUtc < _clock.UtcNow.AddMinutes(-5))
        {
            throw new BusinessRuleException("Appointments cannot be scheduled in the past.", "past_appointment");
        }

        var lockKey = $"apt:{request.DoctorId}:{startUtc:yyyyMMdd}";
        var createdId = await _db.ExecuteInTransactionAsync(async ct =>
        {
            var patientExists = await _db.Patients.AnyAsync(p => p.Id == request.PatientId, ct);
            if (!patientExists)
            {
                throw new NotFoundException(nameof(Patient), request.PatientId);
            }

            var doctor = await _db.Doctors
                .Include(d => d.Schedules)
                .FirstOrDefaultAsync(d => d.Id == request.DoctorId, ct)
                ?? throw new NotFoundException(nameof(Doctor), request.DoctorId);

            if (!doctor.IsActive)
            {
                throw new BusinessRuleException("Cannot book an appointment with an inactive doctor.", "inactive_doctor");
            }

            await ValidateDoctorSlotAvailabilityAsync(doctor, startUtc, endUtc, excludeAppointmentId: null, ct);

            var appointment = new Appointment
            {
                PatientId = request.PatientId,
                DoctorId = request.DoctorId,
                StartTimeUtc = startUtc,
                EndTimeUtc = endUtc,
                DurationMinutes = request.DurationMinutes,
                Reason = request.Reason?.Trim(),
                Notes = request.Notes?.Trim(),
                CreatedAtUtc = _clock.UtcNow,
                CreatedByUserId = _currentUser.UserId
            };

            _db.Appointments.Add(appointment);
            await _db.SaveChangesAsync(ct);
            return appointment.Id;
        }, lockKey, cancellationToken);

        await _audit.LogAsync("AppointmentCreated", nameof(Appointment), createdId.ToString(), null, new { request.PatientId, request.DoctorId, startUtc, request.DurationMinutes }, cancellationToken: cancellationToken);
        return await GetByIdAsync(createdId, cancellationToken);
    }

    public async Task<AppointmentDto> RescheduleAsync(Guid id, RescheduleAppointmentRequestDto request, CancellationToken cancellationToken = default)
    {
        var newStartUtc = DateTime.SpecifyKind(request.StartTimeUtc, DateTimeKind.Utc);
        var newEndUtc = newStartUtc.AddMinutes(request.DurationMinutes);

        if (newStartUtc < _clock.UtcNow.AddMinutes(-5))
        {
            throw new BusinessRuleException("Appointments cannot be rescheduled into the past.");
        }

        var existing = await _db.Appointments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Appointment), id);

        var lockKey = $"apt:{existing.DoctorId}:{newStartUtc:yyyyMMdd}";
        await _db.ExecuteInTransactionAsync(async ct =>
        {
            var appointment = await _db.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct)
                ?? throw new NotFoundException(nameof(Appointment), id);

            EnsureRowVersionMatches(appointment.RowVersion, request.RowVersion);

            var doctor = await _db.Doctors
                .Include(d => d.Schedules)
                .FirstOrDefaultAsync(d => d.Id == appointment.DoctorId, ct)
                ?? throw new NotFoundException(nameof(Doctor), appointment.DoctorId);

            await ValidateDoctorSlotAvailabilityAsync(doctor, newStartUtc, newEndUtc, excludeAppointmentId: id, ct);

            appointment.Reschedule(newStartUtc, request.DurationMinutes);
            if (request.Reason is not null) appointment.Reason = request.Reason.Trim();
            if (request.Notes is not null) appointment.Notes = request.Notes.Trim();
            appointment.UpdatedAtUtc = _clock.UtcNow;
            appointment.UpdatedByUserId = _currentUser.UserId;

            await _db.SaveChangesAsync(ct);
            return true;
        }, lockKey, cancellationToken);

        await _audit.LogAsync("AppointmentRescheduled", nameof(Appointment), id.ToString(), null, new { newStartUtc, request.DurationMinutes }, cancellationToken: cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<AppointmentDto> UpdateStatusAsync(Guid id, UpdateAppointmentStatusRequestDto request, CancellationToken cancellationToken = default)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Appointment), id);

        if (_currentUser.IsInRole(ClinicRoles.Doctor))
        {
            if (_currentUser.DoctorId != appointment.DoctorId || request.Status != AppointmentStatus.Completed)
            {
                throw new ForbiddenAccessException("Doctors may only mark their own checked-in appointments as Completed.");
            }
        }

        EnsureRowVersionMatches(appointment.RowVersion, request.RowVersion);

        var oldStatus = appointment.Status;
        appointment.TransitionStatus(request.Status, request.CancellationReason);
        appointment.UpdatedAtUtc = _clock.UtcNow;
        appointment.UpdatedByUserId = _currentUser.UserId;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("AppointmentStatusChanged", nameof(Appointment), appointment.Id.ToString(), new { Status = oldStatus }, new { Status = appointment.Status, appointment.CancellationReason }, cancellationToken: cancellationToken);

        return MapDto(appointment);
    }

    public async Task CancelAsync(Guid id, string? reason, byte[] rowVersion, CancellationToken cancellationToken = default)
    {
        await UpdateStatusAsync(
            id,
            new UpdateAppointmentStatusRequestDto(
                AppointmentStatus.Cancelled,
                string.IsNullOrWhiteSpace(reason) ? "Cancelled by clinic staff." : reason,
                rowVersion),
            cancellationToken);
    }

    public async Task<IReadOnlyList<AppointmentReminderDto>> GetUpcomingRemindersAsync(int hoursAhead = 24, CancellationToken cancellationToken = default)
    {
        var clampedHours = Math.Clamp(hoursAhead, 1, 168);
        var now = _clock.UtcNow;
        var horizon = now.AddHours(clampedHours);

        var upcoming = await _db.Appointments.AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .Where(a => a.StartTimeUtc >= now
                        && a.StartTimeUtc <= horizon
                        && (a.Status == AppointmentStatus.Scheduled || a.Status == AppointmentStatus.Confirmed))
            .OrderBy(a => a.StartTimeUtc)
            .ToListAsync(cancellationToken);

        return upcoming.Select(a => new AppointmentReminderDto(
            a.Id,
            a.PatientId,
            a.Patient.FullName,
            a.Patient.Phone,
            a.Doctor.FullName,
            a.StartTimeUtc,
            a.Status,
            $"Hello {a.Patient.FullName}, reminder of your dental appointment with {a.Doctor.FullName} on {a.StartTimeUtc:yyyy-MM-dd} at {a.StartTimeUtc:HH:mm} UTC."))
            .ToList();
    }

    private async Task ValidateDoctorSlotAvailabilityAsync(
        Doctor doctor,
        DateTime startUtc,
        DateTime endUtc,
        Guid? excludeAppointmentId,
        CancellationToken ct)
    {
        if (startUtc.Date != endUtc.AddTicks(-1).Date)
        {
            throw new BusinessRuleException("Appointments cannot span across midnight UTC.");
        }

        var startTime = TimeOnly.FromDateTime(startUtc);
        var endTime = TimeOnly.FromDateTime(endUtc);

        var fitsSchedule = doctor.Schedules.Any(s =>
            s.IsActive &&
            s.DayOfWeek == startUtc.DayOfWeek &&
            startTime >= s.StartTime &&
            endTime <= s.EndTime);

        if (!fitsSchedule)
        {
            throw new BusinessRuleException(
                "Requested appointment time is outside the doctor's configured working schedule.",
                "outside_working_hours");
        }

        var overlapsTimeOff = await _db.DoctorTimeOffs.AsNoTracking()
            .AnyAsync(t => t.DoctorId == doctor.Id
                           && t.StartDateTimeUtc < endUtc
                           && t.EndDateTimeUtc > startUtc,
                ct);

        if (overlapsTimeOff)
        {
            throw new ConflictException("Doctor has scheduled time off during the requested slot.");
        }

        var overlapsAppointment = await _db.Appointments.AsNoTracking()
            .AnyAsync(a => a.DoctorId == doctor.Id
                           && a.Id != excludeAppointmentId
                           && a.Status != AppointmentStatus.Cancelled
                           && a.Status != AppointmentStatus.NoShow
                           && a.StartTimeUtc < endUtc
                           && a.EndTimeUtc > startUtc,
                ct);

        if (overlapsAppointment)
        {
            throw new ConflictException("Doctor already has an overlapping appointment during this time slot.");
        }
    }

    private static void EnsureRowVersionMatches(byte[] current, byte[] supplied)
    {
        if (supplied.Length > 0 && current.Length > 0 && !current.SequenceEqual(supplied))
        {
            throw new ConflictException("The appointment was modified by another user. Please refresh and retry.");
        }
    }

    private static AppointmentDto MapDto(Appointment a) => new(
        a.Id, a.PatientId, a.Patient.PatientCode, a.Patient.FullName, a.Patient.Phone,
        a.DoctorId, a.Doctor.FullName, a.Doctor.Specialization,
        a.StartTimeUtc, a.EndTimeUtc, a.DurationMinutes, a.Status,
        a.Reason, a.Notes, a.CancellationReason, a.RowVersion);
}
