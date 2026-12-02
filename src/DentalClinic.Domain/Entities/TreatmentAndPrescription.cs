using DentalClinic.Domain.Common;
using DentalClinic.Domain.Enums;

namespace DentalClinic.Domain.Entities;

public sealed class Procedure : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal DefaultPrice { get; set; }
    public int EstimatedMinutes { get; set; } = 30;
    public bool RequiresTooth { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public sealed class TreatmentPlan : AuditableEntity
{
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public TreatmentPlanStatus Status { get; set; } = TreatmentPlanStatus.Draft;
    public byte[] RowVersion { get; set; } = [];

    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public ICollection<TreatmentItem> Items { get; set; } = new List<TreatmentItem>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

    public decimal EstimatedTotal =>
        Items.Where(i => i.Status != TreatmentItemStatus.Cancelled)
             .Sum(i => i.NetAmount);

    public decimal CompletionPercentage
    {
        get
        {
            var active = Items.Where(i => i.Status != TreatmentItemStatus.Cancelled).ToList();
            if (active.Count == 0) return 0m;
            var completed = active.Count(i => i.Status == TreatmentItemStatus.Completed);
            return decimal.Round(completed * 100m / active.Count, 2, MidpointRounding.AwayFromZero);
        }
    }

    public void MarkCompleted()
    {
        if (Items.Any(i => i.Status is TreatmentItemStatus.Pending or TreatmentItemStatus.Scheduled or TreatmentItemStatus.InProgress))
        {
            throw new BusinessRuleException("Cannot complete treatment plan while items are still pending or in progress.");
        }

        Status = TreatmentPlanStatus.Completed;
    }
}

public sealed class TreatmentItem : BaseEntity
{
    public Guid TreatmentPlanId { get; set; }
    public Guid ProcedureId { get; set; }
    public int? FdiCode { get; set; }
    public string? SurfaceCode { get; set; }
    public decimal UnitPriceSnapshot { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal DiscountAmount { get; set; }
    public TreatmentItemStatus Status { get; set; } = TreatmentItemStatus.Pending;
    public DateTime? CompletedAtUtc { get; set; }
    public Guid? AppointmentId { get; set; }
    public string? Notes { get; set; }

    public TreatmentPlan TreatmentPlan { get; set; } = null!;
    public Procedure Procedure { get; set; } = null!;
    public ToothCatalog? Tooth { get; set; }
    public SurfaceCatalog? Surface { get; set; }
    public Appointment? Appointment { get; set; }
    public InvoiceItem? InvoiceItem { get; set; }

    public decimal NetAmount =>
        Math.Max(0m, decimal.Round(UnitPriceSnapshot * Quantity - DiscountAmount, 2, MidpointRounding.AwayFromZero));
}

public sealed class Prescription : BaseEntity
{
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid? MedicalRecordId { get; set; }
    public string? Notes { get; set; }
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;

    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Appointment? Appointment { get; set; }
    public MedicalRecord? MedicalRecord { get; set; }
    public ICollection<PrescriptionItem> Items { get; set; } = new List<PrescriptionItem>();
}

public sealed class PrescriptionItem : BaseEntity
{
    public Guid PrescriptionId { get; set; }
    public string MedicationName { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string? Instructions { get; set; }

    public Prescription Prescription { get; set; } = null!;
}
