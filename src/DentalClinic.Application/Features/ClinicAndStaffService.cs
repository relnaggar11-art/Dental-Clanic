using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Domain.Entities;
using DentalClinic.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Application.Features;

public interface IClinicSettingsService
{
    Task<ClinicSettingsDto> GetAsync(CancellationToken cancellationToken = default);
    Task<ClinicSettingsDto> UpdateAsync(UpdateClinicSettingsDto request, CancellationToken cancellationToken = default);
}

public interface IEmployeeService
{
    Task<PagedResult<EmployeeDto>> GetAllAsync(PaginationParams pagination, bool? isActive, CancellationToken cancellationToken = default);
    Task<EmployeeDto> CreateAsync(CreateEmployeeRequestDto request, CancellationToken cancellationToken = default);
    Task<EmployeeDto> UpdateAsync(Guid id, UpdateEmployeeRequestDto request, CancellationToken cancellationToken = default);
}

public interface IDoctorService
{
    Task<PagedResult<DoctorDto>> GetAllAsync(PaginationParams pagination, string? specialization, bool? isActive, CancellationToken cancellationToken = default);
    Task<DoctorDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DoctorDto> CreateAsync(CreateDoctorRequestDto request, CancellationToken cancellationToken = default);
    Task<DoctorDto> UpdateAsync(Guid id, UpdateDoctorRequestDto request, CancellationToken cancellationToken = default);
    Task<DoctorDto> UpdateSchedulesAsync(Guid id, UpdateDoctorSchedulesRequestDto request, CancellationToken cancellationToken = default);
    Task<DoctorTimeOffDto> AddTimeOffAsync(Guid doctorId, CreateDoctorTimeOffRequestDto request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DoctorTimeOffDto>> GetTimeOffsAsync(Guid doctorId, DateTime? fromUtc, CancellationToken cancellationToken = default);
    Task<DoctorAvailabilityDto> GetAvailabilityAsync(Guid doctorId, DateOnly date, int? durationMinutes, CancellationToken cancellationToken = default);
}

public sealed class ClinicSettingsService : IClinicSettingsService
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditService _audit;

    public ClinicSettingsService(IApplicationDbContext db, IDateTimeProvider clock, IAuditService audit)
    {
        _db = db;
        _clock = clock;
        _audit = audit;
    }

    public async Task<ClinicSettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _db.ClinicSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("ClinicSettings", "default");

        return new ClinicSettingsDto(
            settings.Id, settings.ClinicName, settings.Phone, settings.Email,
            settings.Address, settings.DefaultSlotMinutes, settings.CurrencyCode, settings.TaxRatePercent);
    }

    public async Task<ClinicSettingsDto> UpdateAsync(UpdateClinicSettingsDto request, CancellationToken cancellationToken = default)
    {
        var settings = await _db.ClinicSettings.FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("ClinicSettings", "default");

        settings.ClinicName = request.ClinicName.Trim();
        settings.Phone = request.Phone?.Trim();
        settings.Email = request.Email?.Trim();
        settings.Address = request.Address?.Trim();
        settings.DefaultSlotMinutes = request.DefaultSlotMinutes;
        settings.CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant();
        settings.TaxRatePercent = request.TaxRatePercent;
        settings.UpdatedAtUtc = _clock.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("ClinicSettingsUpdated", nameof(ClinicSettings), settings.Id.ToString(), null, request, cancellationToken: cancellationToken);

        return new ClinicSettingsDto(
            settings.Id, settings.ClinicName, settings.Phone, settings.Email,
            settings.Address, settings.DefaultSlotMinutes, settings.CurrencyCode, settings.TaxRatePercent);
    }
}

public sealed class EmployeeService : IEmployeeService
{
    private readonly IApplicationDbContext _db;
    private readonly IIdentityAuthService _authService;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditService _audit;

    public EmployeeService(
        IApplicationDbContext db,
        IIdentityAuthService authService,
        ICurrentUserService currentUser,
        IDateTimeProvider clock,
        IAuditService audit)
    {
        _db = db;
        _authService = authService;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
    }

    public async Task<PagedResult<EmployeeDto>> GetAllAsync(PaginationParams pagination, bool? isActive, CancellationToken cancellationToken = default)
    {
        var query = _db.Employees.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim();
            query = query.Where(e => e.FullName.Contains(term) || e.JobTitle.Contains(term) || (e.Department != null && e.Department.Contains(term)));
        }

        if (isActive.HasValue)
        {
            query = query.Where(e => e.IsActive == isActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        query = pagination.IsDescending ? query.OrderByDescending(e => e.FullName) : query.OrderBy(e => e.FullName);

        var employees = await query
            .Skip((pagination.NormalizedPageNumber - 1) * pagination.NormalizedPageSize)
            .Take(pagination.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        var items = employees.Select(e => new EmployeeDto(
            e.Id, e.UserId, e.FullName, e.JobTitle, e.Department, e.HireDate, e.BaseSalary, e.Phone, e.IsActive, e.JobTitle)).ToList();

        return new PagedResult<EmployeeDto>(items, pagination.NormalizedPageNumber, pagination.NormalizedPageSize, totalCount);
    }

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.Role == ClinicRoles.Doctor)
        {
            throw new BusinessRuleException("Use the Doctors endpoint to create doctor accounts.");
        }

        var user = await _authService.CreateUserAsync(
            new CreateUserRequestDto(request.FullName, request.Email, request.UserName, request.Password, request.Role, request.Phone),
            cancellationToken);

        var employee = new Employee
        {
            UserId = user.Id,
            FullName = request.FullName.Trim(),
            JobTitle = request.JobTitle.Trim(),
            Department = request.Department?.Trim(),
            HireDate = request.HireDate,
            BaseSalary = decimal.Round(request.BaseSalary, 2, MidpointRounding.AwayFromZero),
            Phone = request.Phone?.Trim(),
            IsActive = true,
            CreatedAtUtc = _clock.UtcNow,
            CreatedByUserId = _currentUser.UserId
        };

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("EmployeeCreated", nameof(Employee), employee.Id.ToString(), null, new { employee.FullName, employee.JobTitle }, cancellationToken: cancellationToken);

        return new EmployeeDto(employee.Id, employee.UserId, employee.FullName, employee.JobTitle, employee.Department, employee.HireDate, employee.BaseSalary, employee.Phone, employee.IsActive, request.Role);
    }

    public async Task<EmployeeDto> UpdateAsync(Guid id, UpdateEmployeeRequestDto request, CancellationToken cancellationToken = default)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Employee), id);

        employee.FullName = request.FullName.Trim();
        employee.JobTitle = request.JobTitle.Trim();
        employee.Department = request.Department?.Trim();
        employee.BaseSalary = decimal.Round(request.BaseSalary, 2, MidpointRounding.AwayFromZero);
        employee.Phone = request.Phone?.Trim();
        employee.IsActive = request.IsActive;
        employee.UpdatedAtUtc = _clock.UtcNow;
        employee.UpdatedByUserId = _currentUser.UserId;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("EmployeeUpdated", nameof(Employee), employee.Id.ToString(), null, request, cancellationToken: cancellationToken);

        return new EmployeeDto(employee.Id, employee.UserId, employee.FullName, employee.JobTitle, employee.Department, employee.HireDate, employee.BaseSalary, employee.Phone, employee.IsActive, employee.JobTitle);
    }
}

public sealed class DoctorService : IDoctorService
{
    private readonly IApplicationDbContext _db;
    private readonly IIdentityAuthService _authService;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditService _audit;

    public DoctorService(
        IApplicationDbContext db,
        IIdentityAuthService authService,
        ICurrentUserService currentUser,
        IDateTimeProvider clock,
        IAuditService audit)
    {
        _db = db;
        _authService = authService;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
    }

    public async Task<PagedResult<DoctorDto>> GetAllAsync(PaginationParams pagination, string? specialization, bool? isActive, CancellationToken cancellationToken = default)
    {
        var query = _db.Doctors.AsNoTracking().Include(d => d.Schedules).AsQueryable();

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim();
            query = query.Where(d => d.FullName.Contains(term) || d.Specialization.Contains(term) || d.LicenseNumber.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(specialization))
        {
            var spec = specialization.Trim();
            query = query.Where(d => d.Specialization.Contains(spec));
        }

        if (isActive.HasValue)
        {
            query = query.Where(d => d.IsActive == isActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        query = pagination.IsDescending ? query.OrderByDescending(d => d.FullName) : query.OrderBy(d => d.FullName);

        var doctors = await query
            .Skip((pagination.NormalizedPageNumber - 1) * pagination.NormalizedPageSize)
            .Take(pagination.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        var items = doctors.Select(MapDoctor).ToList();
        return new PagedResult<DoctorDto>(items, pagination.NormalizedPageNumber, pagination.NormalizedPageSize, totalCount);
    }

    public async Task<DoctorDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var doctor = await _db.Doctors.AsNoTracking()
            .Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Doctor), id);

        return MapDoctor(doctor);
    }

    public async Task<DoctorDto> CreateAsync(CreateDoctorRequestDto request, CancellationToken cancellationToken = default)
    {
        var license = request.LicenseNumber.Trim();
        if (await _db.Doctors.AnyAsync(d => d.LicenseNumber == license, cancellationToken))
        {
            throw new ConflictException($"A doctor with license number '{license}' already exists.");
        }

        var userId = await _authService.EnsureDoctorUserAsync(
            request.FullName, request.Email, request.UserName, request.Password, request.Phone, cancellationToken);

        var doctor = new Doctor
        {
            UserId = userId,
            FullName = request.FullName.Trim(),
            Specialization = request.Specialization.Trim(),
            LicenseNumber = license,
            Phone = request.Phone?.Trim(),
            ConsultationFee = decimal.Round(request.ConsultationFee, 2, MidpointRounding.AwayFromZero),
            Bio = request.Bio?.Trim(),
            IsActive = true,
            CreatedAtUtc = _clock.UtcNow,
            CreatedByUserId = _currentUser.UserId
        };

        _db.Doctors.Add(doctor);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("DoctorCreated", nameof(Doctor), doctor.Id.ToString(), null, new { doctor.FullName, doctor.Specialization, doctor.LicenseNumber }, cancellationToken: cancellationToken);

        return MapDoctor(doctor);
    }

    public async Task<DoctorDto> UpdateAsync(Guid id, UpdateDoctorRequestDto request, CancellationToken cancellationToken = default)
    {
        var doctor = await _db.Doctors
            .Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Doctor), id);

        var license = request.LicenseNumber.Trim();
        if (await _db.Doctors.AnyAsync(d => d.LicenseNumber == license && d.Id != id, cancellationToken))
        {
            throw new ConflictException($"License number '{license}' is already assigned to another doctor.");
        }

        doctor.FullName = request.FullName.Trim();
        doctor.Specialization = request.Specialization.Trim();
        doctor.LicenseNumber = license;
        doctor.Phone = request.Phone?.Trim();
        doctor.ConsultationFee = decimal.Round(request.ConsultationFee, 2, MidpointRounding.AwayFromZero);
        doctor.Bio = request.Bio?.Trim();
        doctor.IsActive = request.IsActive;
        doctor.UpdatedAtUtc = _clock.UtcNow;
        doctor.UpdatedByUserId = _currentUser.UserId;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("DoctorUpdated", nameof(Doctor), doctor.Id.ToString(), null, new { doctor.FullName, doctor.IsActive }, cancellationToken: cancellationToken);

        return MapDoctor(doctor);
    }

    public async Task<DoctorDto> UpdateSchedulesAsync(Guid id, UpdateDoctorSchedulesRequestDto request, CancellationToken cancellationToken = default)
    {
        var doctor = await _db.Doctors
            .Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Doctor), id);

        // Validate no overlapping schedule blocks within the same day of week
        foreach (var group in request.Schedules.Where(s => s.IsActive).GroupBy(s => s.DayOfWeek))
        {
            var ordered = group.OrderBy(s => s.StartTime).ToList();
            for (var i = 0; i < ordered.Count; i++)
            {
                if (ordered[i].EndTime <= ordered[i].StartTime)
                {
                    throw new BusinessRuleException($"Schedule end time must be after start time on {group.Key}.");
                }

                if (i > 0 && ordered[i].StartTime < ordered[i - 1].EndTime)
                {
                    throw new BusinessRuleException($"Overlapping working schedules detected on {group.Key}.");
                }
            }
        }

        _db.DoctorSchedules.RemoveRange(doctor.Schedules);
        doctor.Schedules.Clear();

        foreach (var item in request.Schedules)
        {
            var schedule = new DoctorSchedule
            {
                DoctorId = doctor.Id,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime,
                SlotDurationMinutes = item.SlotDurationMinutes,
                IsActive = item.IsActive
            };
            doctor.Schedules.Add(schedule);
            _db.DoctorSchedules.Add(schedule);
        }

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("DoctorSchedulesUpdated", nameof(Doctor), doctor.Id.ToString(), cancellationToken: cancellationToken);

        return MapDoctor(doctor);
    }

    public async Task<DoctorTimeOffDto> AddTimeOffAsync(Guid doctorId, CreateDoctorTimeOffRequestDto request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsInRole(ClinicRoles.Admin) && _currentUser.DoctorId != doctorId)
        {
            throw new ForbiddenAccessException("Doctors may only add time off for their own schedule.");
        }

        var doctor = await _db.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Id == doctorId, cancellationToken)
            ?? throw new NotFoundException(nameof(Doctor), doctorId);

        if (!doctor.IsActive)
        {
            throw new BusinessRuleException("Cannot record time off for an inactive doctor.");
        }

        if (request.EndDateTimeUtc <= request.StartDateTimeUtc)
        {
            throw new BusinessRuleException("Time-off end must be after start.");
        }

        var hasConflictingAppointments = await _db.Appointments.AsNoTracking()
            .AnyAsync(a => a.DoctorId == doctorId
                           && a.Status != AppointmentStatus.Cancelled
                           && a.Status != AppointmentStatus.NoShow
                           && a.StartTimeUtc < request.EndDateTimeUtc
                           && a.EndTimeUtc > request.StartDateTimeUtc,
                cancellationToken);

        if (hasConflictingAppointments)
        {
            throw new ConflictException("Doctor has active appointments during the requested time-off window. Reschedule or cancel them first.");
        }

        var timeOff = new DoctorTimeOff
        {
            DoctorId = doctorId,
            StartDateTimeUtc = request.StartDateTimeUtc,
            EndDateTimeUtc = request.EndDateTimeUtc,
            Reason = request.Reason?.Trim(),
            CreatedAtUtc = _clock.UtcNow,
            CreatedByUserId = _currentUser.UserId
        };

        _db.DoctorTimeOffs.Add(timeOff);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("DoctorTimeOffAdded", nameof(DoctorTimeOff), timeOff.Id.ToString(), null, new { doctorId, request.StartDateTimeUtc, request.EndDateTimeUtc }, cancellationToken: cancellationToken);

        return new DoctorTimeOffDto(timeOff.Id, timeOff.DoctorId, timeOff.StartDateTimeUtc, timeOff.EndDateTimeUtc, timeOff.Reason);
    }

    public async Task<IReadOnlyList<DoctorTimeOffDto>> GetTimeOffsAsync(Guid doctorId, DateTime? fromUtc, CancellationToken cancellationToken = default)
    {
        var query = _db.DoctorTimeOffs.AsNoTracking().Where(t => t.DoctorId == doctorId);
        if (fromUtc.HasValue)
        {
            query = query.Where(t => t.EndDateTimeUtc >= fromUtc.Value);
        }

        return await query
            .OrderBy(t => t.StartDateTimeUtc)
            .Select(t => new DoctorTimeOffDto(t.Id, t.DoctorId, t.StartDateTimeUtc, t.EndDateTimeUtc, t.Reason))
            .ToListAsync(cancellationToken);
    }

    public async Task<DoctorAvailabilityDto> GetAvailabilityAsync(Guid doctorId, DateOnly date, int? durationMinutes, CancellationToken cancellationToken = default)
    {
        var doctor = await _db.Doctors.AsNoTracking()
            .Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == doctorId, cancellationToken)
            ?? throw new NotFoundException(nameof(Doctor), doctorId);

        if (!doctor.IsActive)
        {
            return new DoctorAvailabilityDto(doctorId, date, durationMinutes ?? 30, []);
        }

        var daySchedules = doctor.Schedules
            .Where(s => s.IsActive && s.DayOfWeek == date.DayOfWeek)
            .OrderBy(s => s.StartTime)
            .ToList();

        if (daySchedules.Count == 0)
        {
            return new DoctorAvailabilityDto(doctorId, date, durationMinutes ?? 30, []);
        }

        var defaultDuration = durationMinutes ?? daySchedules.First().SlotDurationMinutes;
        if (defaultDuration is < 10 or > 240)
        {
            throw new BusinessRuleException("Duration must be between 10 and 240 minutes.");
        }

        var dayStartUtc = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEndUtc = date.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var timeOffs = await _db.DoctorTimeOffs.AsNoTracking()
            .Where(t => t.DoctorId == doctorId && t.StartDateTimeUtc < dayEndUtc && t.EndDateTimeUtc > dayStartUtc)
            .Select(t => new { t.StartDateTimeUtc, t.EndDateTimeUtc })
            .ToListAsync(cancellationToken);

        var booked = await _db.Appointments.AsNoTracking()
            .Where(a => a.DoctorId == doctorId
                        && a.Status != AppointmentStatus.Cancelled
                        && a.Status != AppointmentStatus.NoShow
                        && a.StartTimeUtc < dayEndUtc
                        && a.EndTimeUtc > dayStartUtc)
            .Select(a => new { a.StartTimeUtc, a.EndTimeUtc })
            .ToListAsync(cancellationToken);

        var availableSlots = new List<TimeSlotDto>();
        var now = _clock.UtcNow;

        foreach (var schedule in daySchedules)
        {
            var step = schedule.SlotDurationMinutes > 0 ? schedule.SlotDurationMinutes : 30;
            var cursor = date.ToDateTime(schedule.StartTime, DateTimeKind.Utc);
            var windowEnd = date.ToDateTime(schedule.EndTime, DateTimeKind.Utc);

            while (cursor.AddMinutes(defaultDuration) <= windowEnd)
            {
                var slotEnd = cursor.AddMinutes(defaultDuration);
                var overlapsTimeOff = timeOffs.Any(t => cursor < t.EndDateTimeUtc && slotEnd > t.StartDateTimeUtc);
                var overlapsBooking = booked.Any(b => cursor < b.EndTimeUtc && slotEnd > b.StartTimeUtc);

                if (!overlapsTimeOff && !overlapsBooking && slotEnd > now)
                {
                    availableSlots.Add(new TimeSlotDto(cursor, slotEnd));
                }

                cursor = cursor.AddMinutes(step);
            }
        }

        return new DoctorAvailabilityDto(doctorId, date, defaultDuration, availableSlots);
    }

    private static DoctorDto MapDoctor(Doctor d) => new(
        d.Id,
        d.UserId,
        d.FullName,
        d.Specialization,
        d.LicenseNumber,
        d.Phone,
        d.ConsultationFee,
        d.Bio,
        d.IsActive,
        d.Schedules
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .Select(s => new DoctorScheduleItemDto(s.DayOfWeek, s.StartTime, s.EndTime, s.SlotDurationMinutes, s.IsActive))
            .ToList());
}
