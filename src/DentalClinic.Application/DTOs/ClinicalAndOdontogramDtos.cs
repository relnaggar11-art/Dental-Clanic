using DentalClinic.Domain.Enums;

namespace DentalClinic.Application.DTOs;

public sealed record CreateDiagnosisDto(
    string? Code,
    string Title,
    string? Description,
    int? FdiToothCode,
    string? SurfaceCode);

public sealed record DiagnosisDto(
    Guid Id,
    string? Code,
    string Title,
    string? Description,
    int? FdiToothCode,
    string? SurfaceCode);

public sealed record MedicalRecordAddendumDto(
    Guid Id,
    Guid DoctorId,
    string DoctorName,
    string Note,
    DateTime CreatedAtUtc);

public sealed record CreateMedicalRecordRequestDto(
    Guid PatientId,
    Guid? AppointmentId,
    string ChiefComplaint,
    string? ExaminationFindings,
    string? ClinicalNotes,
    IReadOnlyList<CreateDiagnosisDto>? Diagnoses,
    bool FinalizeNow);

public sealed record UpdateMedicalRecordRequestDto(
    string ChiefComplaint,
    string? ExaminationFindings,
    string? ClinicalNotes,
    IReadOnlyList<CreateDiagnosisDto>? Diagnoses,
    byte[] RowVersion);

public sealed record AddMedicalRecordAddendumRequestDto(string Note);

public sealed record MedicalRecordDto(
    Guid Id,
    Guid PatientId,
    string PatientName,
    Guid DoctorId,
    string DoctorName,
    Guid? AppointmentId,
    string ChiefComplaint,
    string? ExaminationFindings,
    string? ClinicalNotes,
    bool IsFinalized,
    DateTime? FinalizedAtUtc,
    DateTime CreatedAtUtc,
    byte[] RowVersion,
    IReadOnlyList<DiagnosisDto> Diagnoses,
    IReadOnlyList<MedicalRecordAddendumDto> Addenda);

public sealed record ToothCatalogDto(
    int FdiCode,
    DentitionType DentitionType,
    byte Quadrant,
    DentalArch Arch,
    string ToothName,
    bool IsAnterior);

public sealed record SurfaceCatalogDto(string SurfaceCode, string SurfaceName);

public sealed record DentalCatalogDto(
    IReadOnlyList<ToothCatalogDto> Teeth,
    IReadOnlyList<SurfaceCatalogDto> Surfaces);

public sealed record UpdateToothStatusRequestDto(ToothStructuralStatus StructuralStatus);

public sealed record RecordToothConditionRequestDto(
    int FdiToothCode,
    string? SurfaceCode,
    ToothConditionType ConditionType,
    ToothConditionStatus ConditionStatus,
    string? Material,
    Guid? MedicalRecordId,
    Guid? TreatmentItemId,
    string? Notes);

public sealed record ToothConditionDto(
    Guid Id,
    int FdiCode,
    string? SurfaceCode,
    Guid DoctorId,
    string DoctorName,
    Guid? MedicalRecordId,
    Guid? TreatmentItemId,
    ToothConditionType ConditionType,
    ToothConditionStatus ConditionStatus,
    string? Material,
    string? Notes,
    DateTime RecordedAtUtc);

public sealed record PatientToothChartItemDto(
    int FdiCode,
    DentitionType DentitionType,
    byte Quadrant,
    DentalArch Arch,
    string ToothName,
    bool IsAnterior,
    ToothStructuralStatus StructuralStatus,
    DateTime? LastUpdatedAtUtc,
    IReadOnlyList<ToothConditionDto> Conditions);

public sealed record PatientDentalChartDto(
    Guid PatientId,
    string PatientName,
    IReadOnlyList<PatientToothChartItemDto> Teeth);
