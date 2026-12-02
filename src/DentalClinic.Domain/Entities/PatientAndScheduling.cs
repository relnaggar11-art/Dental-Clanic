using DentalClinic.Domain.Common;
using DentalClinic.Domain.Enums;

namespace DentalClinic.Domain.Entities;

public sealed class Patient : AuditableEntity, ISoftDeletable
{
    public string PatientCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? NationalId { get; set; }
    public DateOnly DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    public string? BloodType { get; set; }
    public string? Address { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public string? Allergies { get; set; }
    public string? ChronicConditions { get; set; }
    public string? Notes { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public Guid? DeletedByUserId { get; set; }

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();
    public ICollection<PatientAttachment> Attachments { get; set; } = new List<PatientAttachment>();
    public ICollection<PatientToothStatus> ToothStatuses { get; set; } = new List<PatientToothStatus>();
    public ICollection<ToothCondition> ToothConditions { get; set; } = new List<ToothCondition>();
    public ICollection<TreatmentPlan> TreatmentPlans { get; set; } = new List<TreatmentPlan>();
    public ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}

public sealed class PatientAttachment : BaseEntity, ISoftDeletable
{
    public Guid PatientId { get; set; }
    public Guid? MedicalRecordId { get; set; }
    public Guid UploadedByUserId { get; set; }
    public AttachmentCategory Category { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string? Notes { get; set; }
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public Guid? DeletedByUserId { get; set; }

    public Patient Patient { get; set; } = null!;
    public MedicalRecord? MedicalRecord { get; set; }
}

public sealed class Appointment : AuditableEntity
{
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public DateTime StartTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
    public int DurationMinutes { get; set; }
    public AppointmentStatus Status { get; private set; } = AppointmentStatus.Scheduled;
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    public string? CancellationReason { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public MedicalRecord? MedicalRecord { get; set; }

    public bool IsActiveSlot() =>
        Status is not (AppointmentStatus.Cancelled or AppointmentStatus.NoShow);

    public void Reschedule(DateTime newStartTimeUtc, int durationMinutes)
    {
        if (Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled or AppointmentStatus.NoShow)
        {
            throw new ConflictException($"Cannot reschedule an appointment in '{Status}' status.");
        }

        if (durationMinutes is < 10 or > 240)
        {
            throw new BusinessRuleException("Appointment duration must be between 10 and 240 minutes.");
        }

        StartTimeUtc = newStartTimeUtc;
        DurationMinutes = durationMinutes;
        EndTimeUtc = newStartTimeUtc.AddMinutes(durationMinutes);
    }

    public void TransitionStatus(AppointmentStatus newStatus, string? cancellationReason = null)
    {
        if (Status == newStatus)
        {
            return;
        }

        var allowed = Status switch
        {
            AppointmentStatus.Scheduled => newStatus is AppointmentStatus.Confirmed or AppointmentStatus.CheckedIn or AppointmentStatus.Cancelled or AppointmentStatus.NoShow,
            AppointmentStatus.Confirmed => newStatus is AppointmentStatus.CheckedIn or AppointmentStatus.Cancelled or AppointmentStatus.NoShow,
            AppointmentStatus.CheckedIn => newStatus is AppointmentStatus.Completed or AppointmentStatus.Cancelled or AppointmentStatus.NoShow,
            _ => false
        };

        if (!allowed)
        {
            throw new BusinessRuleException(
                $"Invalid appointment status transition from '{Status}' to '{newStatus}'.",
                "invalid_appointment_transition");
        }

        if (newStatus == AppointmentStatus.Cancelled)
        {
            if (string.IsNullOrWhiteSpace(cancellationReason))
            {
                throw new BusinessRuleException("A cancellation reason is required when cancelling an appointment.");
            }
            CancellationReason = cancellationReason.Trim();
        }

        Status = newStatus;
    }
}
