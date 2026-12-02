using DentalClinic.Domain.Common;
using DentalClinic.Domain.Enums;

namespace DentalClinic.Domain.Entities;

public sealed class MedicalRecord : AuditableEntity
{
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid? AppointmentId { get; set; }
    public string ChiefComplaint { get; set; } = string.Empty;
    public string? ExaminationFindings { get; set; }
    public string? ClinicalNotes { get; set; }
    public bool IsFinalized { get; private set; }
    public DateTime? FinalizedAtUtc { get; private set; }
    public byte[] RowVersion { get; set; } = [];

    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Appointment? Appointment { get; set; }
    public ICollection<Diagnosis> Diagnoses { get; set; } = new List<Diagnosis>();
    public ICollection<MedicalRecordAddendum> Addenda { get; set; } = new List<MedicalRecordAddendum>();
    public ICollection<PatientAttachment> Attachments { get; set; } = new List<PatientAttachment>();
    public ICollection<ToothCondition> ToothConditions { get; set; } = new List<ToothCondition>();

    public void UpdateDraft(string chiefComplaint, string? examinationFindings, string? clinicalNotes)
    {
        if (IsFinalized)
        {
            throw new ConflictException("Finalized medical records are immutable and cannot be modified. Add an addendum instead.");
        }

        ChiefComplaint = chiefComplaint;
        ExaminationFindings = examinationFindings;
        ClinicalNotes = clinicalNotes;
    }

    public void FinalizeRecord(DateTime finalizedAtUtc)
    {
        if (IsFinalized)
        {
            return;
        }

        IsFinalized = true;
        FinalizedAtUtc = finalizedAtUtc;
    }
}

public sealed class MedicalRecordAddendum : BaseEntity
{
    public Guid MedicalRecordId { get; set; }
    public Guid DoctorId { get; set; }
    public string Note { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public MedicalRecord MedicalRecord { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
}

public sealed class Diagnosis : BaseEntity
{
    public Guid MedicalRecordId { get; set; }
    public string? Code { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? FdiToothCode { get; set; }
    public string? SurfaceCode { get; set; }

    public MedicalRecord MedicalRecord { get; set; } = null!;
    public ToothCatalog? Tooth { get; set; }
    public SurfaceCatalog? Surface { get; set; }
}

public sealed class ToothCatalog
{
    public int FdiCode { get; set; }
    public DentitionType DentitionType { get; set; }
    public byte Quadrant { get; set; }
    public DentalArch Arch { get; set; }
    public string ToothName { get; set; } = string.Empty;
    public bool IsAnterior { get; set; }
}

public sealed class SurfaceCatalog
{
    public string SurfaceCode { get; set; } = string.Empty;
    public string SurfaceName { get; set; } = string.Empty;
}

public sealed class PatientToothStatus : BaseEntity
{
    public Guid PatientId { get; set; }
    public int FdiCode { get; set; }
    public ToothStructuralStatus StructuralStatus { get; set; } = ToothStructuralStatus.Present;
    public Guid UpdatedByDoctorId { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Patient Patient { get; set; } = null!;
    public ToothCatalog Tooth { get; set; } = null!;
    public Doctor UpdatedByDoctor { get; set; } = null!;
}

public sealed class ToothCondition : BaseEntity
{
    public Guid PatientId { get; set; }
    public int FdiCode { get; set; }
    public string? SurfaceCode { get; set; }
    public Guid DoctorId { get; set; }
    public Guid? MedicalRecordId { get; set; }
    public Guid? TreatmentItemId { get; set; }
    public ToothConditionType ConditionType { get; set; }
    public ToothConditionStatus ConditionStatus { get; set; }
    public string? Material { get; set; }
    public string? Notes { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;

    public Patient Patient { get; set; } = null!;
    public ToothCatalog Tooth { get; set; } = null!;
    public SurfaceCatalog? Surface { get; set; }
    public Doctor Doctor { get; set; } = null!;
    public MedicalRecord? MedicalRecord { get; set; }
    public TreatmentItem? TreatmentItem { get; set; }
}
