using DentalClinic.Domain.Enums;

namespace DentalClinic.Application.DTOs;

public sealed record CreatePatientRequestDto(
    string FullName,
    string Phone,
    string? Email,
    string? NationalId,
    DateOnly DateOfBirth,
    Gender Gender,
    string? BloodType,
    string? Address,
    string? EmergencyContactName,
    string? EmergencyContactPhone,
    string? Allergies,
    string? ChronicConditions,
    string? Notes);

public sealed record UpdatePatientRequestDto(
    string FullName,
    string Phone,
    string? Email,
    string? NationalId,
    DateOnly DateOfBirth,
    Gender Gender,
    string? BloodType,
    string? Address,
    string? EmergencyContactName,
    string? EmergencyContactPhone,
    string? Allergies,
    string? ChronicConditions,
    string? Notes);

public sealed record PatientListItemDto(
    Guid Id,
    string PatientCode,
    string FullName,
    string Phone,
    DateOnly DateOfBirth,
    Gender Gender,
    bool HasMedicalAlerts,
    DateTime CreatedAtUtc);

public sealed record PatientDetailDto(
    Guid Id,
    string PatientCode,
    string FullName,
    string Phone,
    string? Email,
    string? NationalId,
    DateOnly DateOfBirth,
    int AgeYears,
    Gender Gender,
    string? BloodType,
    string? Address,
    string? EmergencyContactName,
    string? EmergencyContactPhone,
    string? Allergies,
    string? ChronicConditions,
    string? Notes,
    int TotalAppointments,
    int UpcomingAppointments,
    int ActiveTreatmentPlans,
    decimal OutstandingBalance,
    DateTime CreatedAtUtc);

public sealed record PatientAttachmentDto(
    Guid Id,
    Guid PatientId,
    Guid? MedicalRecordId,
    AttachmentCategory Category,
    string OriginalFileName,
    string ContentType,
    long FileSizeBytes,
    string? Notes,
    DateTime UploadedAtUtc);

public sealed record CreateAppointmentRequestDto(
    Guid PatientId,
    Guid DoctorId,
    DateTime StartTimeUtc,
    int DurationMinutes,
    string? Reason,
    string? Notes);

public sealed record RescheduleAppointmentRequestDto(
    DateTime StartTimeUtc,
    int DurationMinutes,
    string? Reason,
    string? Notes,
    byte[] RowVersion);

public sealed record UpdateAppointmentStatusRequestDto(
    AppointmentStatus Status,
    string? CancellationReason,
    byte[] RowVersion);

public sealed record AppointmentDto(
    Guid Id,
    Guid PatientId,
    string PatientCode,
    string PatientName,
    string PatientPhone,
    Guid DoctorId,
    string DoctorName,
    string DoctorSpecialization,
    DateTime StartTimeUtc,
    DateTime EndTimeUtc,
    int DurationMinutes,
    AppointmentStatus Status,
    string? Reason,
    string? Notes,
    string? CancellationReason,
    byte[] RowVersion);

public sealed record AppointmentReminderDto(
    Guid AppointmentId,
    Guid PatientId,
    string PatientName,
    string PatientPhone,
    string DoctorName,
    DateTime StartTimeUtc,
    AppointmentStatus Status,
    string SuggestedMessage);
