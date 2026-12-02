using DentalClinic.Domain.Enums;

namespace DentalClinic.Application.DTOs;

public sealed record CreateProcedureRequestDto(
    string Code,
    string Name,
    string Category,
    decimal DefaultPrice,
    int EstimatedMinutes,
    bool RequiresTooth);

public sealed record UpdateProcedureRequestDto(
    string Name,
    string Category,
    decimal DefaultPrice,
    int EstimatedMinutes,
    bool RequiresTooth,
    bool IsActive);

public sealed record ProcedureDto(
    Guid Id,
    string Code,
    string Name,
    string Category,
    decimal DefaultPrice,
    int EstimatedMinutes,
    bool RequiresTooth,
    bool IsActive);

public sealed record CreateTreatmentItemRequestDto(
    Guid ProcedureId,
    int? FdiCode,
    string? SurfaceCode,
    int Quantity,
    decimal DiscountAmount,
    decimal? OverrideUnitPrice,
    Guid? AppointmentId,
    string? Notes);

public sealed record CreateTreatmentPlanRequestDto(
    Guid PatientId,
    string Title,
    string? Notes,
    TreatmentPlanStatus InitialStatus,
    IReadOnlyList<CreateTreatmentItemRequestDto> Items);

public sealed record UpdateTreatmentPlanRequestDto(
    string Title,
    string? Notes,
    TreatmentPlanStatus Status,
    byte[] RowVersion);

public sealed record UpdateTreatmentItemStatusRequestDto(
    TreatmentItemStatus Status,
    bool UpdateDentalChartOnCompletion);

public sealed record TreatmentItemDto(
    Guid Id,
    Guid ProcedureId,
    string ProcedureCode,
    string ProcedureName,
    int? FdiCode,
    string? SurfaceCode,
    decimal UnitPriceSnapshot,
    int Quantity,
    decimal DiscountAmount,
    decimal NetAmount,
    TreatmentItemStatus Status,
    DateTime? CompletedAtUtc,
    Guid? AppointmentId,
    string? Notes,
    bool IsBilled);

public sealed record TreatmentPlanDto(
    Guid Id,
    Guid PatientId,
    string PatientName,
    Guid DoctorId,
    string DoctorName,
    string Title,
    string? Notes,
    TreatmentPlanStatus Status,
    decimal EstimatedTotal,
    decimal CompletionPercentage,
    DateTime CreatedAtUtc,
    byte[] RowVersion,
    IReadOnlyList<TreatmentItemDto> Items);

public sealed record CreatePrescriptionItemRequestDto(
    string MedicationName,
    string Dosage,
    string Frequency,
    string Duration,
    string? Instructions);

public sealed record CreatePrescriptionRequestDto(
    Guid PatientId,
    Guid? AppointmentId,
    Guid? MedicalRecordId,
    string? Notes,
    IReadOnlyList<CreatePrescriptionItemRequestDto> Items);

public sealed record PrescriptionItemDto(
    Guid Id,
    string MedicationName,
    string Dosage,
    string Frequency,
    string Duration,
    string? Instructions);

public sealed record PrescriptionDto(
    Guid Id,
    Guid PatientId,
    string PatientName,
    Guid DoctorId,
    string DoctorName,
    Guid? AppointmentId,
    Guid? MedicalRecordId,
    string? Notes,
    DateTime IssuedAtUtc,
    IReadOnlyList<PrescriptionItemDto> Items);
