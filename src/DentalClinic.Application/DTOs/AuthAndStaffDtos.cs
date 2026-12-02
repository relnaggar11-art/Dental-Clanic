using DentalClinic.Domain.Enums;

namespace DentalClinic.Application.DTOs;

public sealed record LoginRequestDto(string EmailOrUserName, string Password);
public sealed record RefreshTokenRequestDto(string RefreshToken);
public sealed record LogoutRequestDto(string RefreshToken);
public sealed record ChangePasswordRequestDto(string CurrentPassword, string NewPassword);
public sealed record ResetPasswordRequestDto(string NewPassword);
public sealed record UpdateUserStatusRequestDto(bool IsActive);

public sealed record AuthenticatedUserDto(
    Guid Id,
    string FullName,
    string Email,
    string UserName,
    string Role,
    Guid? DoctorId);

public sealed record AuthResponseDto(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string RefreshToken,
    AuthenticatedUserDto User);

public sealed record CreateUserRequestDto(
    string FullName,
    string Email,
    string UserName,
    string Password,
    string Role,
    string? Phone);

public sealed record UserSummaryDto(
    Guid Id,
    string FullName,
    string Email,
    string UserName,
    string Role,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc,
    Guid? DoctorId);

public sealed record CreateEmployeeRequestDto(
    string FullName,
    string Email,
    string UserName,
    string Password,
    string Role,
    string JobTitle,
    string? Department,
    DateOnly HireDate,
    decimal BaseSalary,
    string? Phone);

public sealed record UpdateEmployeeRequestDto(
    string FullName,
    string JobTitle,
    string? Department,
    decimal BaseSalary,
    string? Phone,
    bool IsActive);

public sealed record EmployeeDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string JobTitle,
    string? Department,
    DateOnly HireDate,
    decimal BaseSalary,
    string? Phone,
    bool IsActive,
    string Role);

public sealed record ClinicSettingsDto(
    Guid Id,
    string ClinicName,
    string? Phone,
    string? Email,
    string? Address,
    int DefaultSlotMinutes,
    string CurrencyCode,
    decimal TaxRatePercent);

public sealed record UpdateClinicSettingsDto(
    string ClinicName,
    string? Phone,
    string? Email,
    string? Address,
    int DefaultSlotMinutes,
    string CurrencyCode,
    decimal TaxRatePercent);

public sealed record CreateDoctorRequestDto(
    string FullName,
    string Email,
    string UserName,
    string Password,
    string Specialization,
    string LicenseNumber,
    string? Phone,
    decimal ConsultationFee,
    string? Bio);

public sealed record UpdateDoctorRequestDto(
    string FullName,
    string Specialization,
    string LicenseNumber,
    string? Phone,
    decimal ConsultationFee,
    string? Bio,
    bool IsActive);

public sealed record DoctorScheduleItemDto(
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int SlotDurationMinutes,
    bool IsActive);

public sealed record UpdateDoctorSchedulesRequestDto(IReadOnlyList<DoctorScheduleItemDto> Schedules);

public sealed record CreateDoctorTimeOffRequestDto(
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    string? Reason);

public sealed record DoctorTimeOffDto(
    Guid Id,
    Guid DoctorId,
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    string? Reason);

public sealed record DoctorDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string Specialization,
    string LicenseNumber,
    string? Phone,
    decimal ConsultationFee,
    string? Bio,
    bool IsActive,
    IReadOnlyList<DoctorScheduleItemDto> Schedules);

public sealed record TimeSlotDto(DateTime StartTimeUtc, DateTime EndTimeUtc);

public sealed record DoctorAvailabilityDto(
    Guid DoctorId,
    DateOnly Date,
    int DurationMinutes,
    IReadOnlyList<TimeSlotDto> AvailableSlots);
