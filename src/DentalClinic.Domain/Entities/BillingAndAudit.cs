using DentalClinic.Domain.Common;
using DentalClinic.Domain.Enums;

namespace DentalClinic.Domain.Entities;

public sealed class Invoice : AuditableEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public Guid PatientId { get; set; }
    public Guid? TreatmentPlanId { get; set; }
    public decimal Subtotal { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Draft;
    public DateTime? IssuedAtUtc { get; private set; }
    public DateOnly? DueDate { get; set; }
    public string? VoidReason { get; private set; }
    public string? Notes { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public Patient Patient { get; set; } = null!;
    public TreatmentPlan? TreatmentPlan { get; set; }
    public ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public decimal OutstandingBalance =>
        Math.Max(0m, decimal.Round(TotalAmount - PaidAmount, 2, MidpointRounding.AwayFromZero));

    public void RecalculateTotals(decimal invoiceLevelDiscount, decimal taxRatePercent)
    {
        if (Status != InvoiceStatus.Draft)
        {
            throw new ConflictException("Only draft invoices can have their totals recalculated.");
        }

        var gross = Items.Sum(i => decimal.Round(i.UnitPrice * i.Quantity, 2, MidpointRounding.AwayFromZero));
        var itemDiscounts = Items.Sum(i => i.DiscountAmount);
        var subtotalAfterItems = Math.Max(0m, gross - itemDiscounts);
        var clampedDiscount = Math.Clamp(decimal.Round(invoiceLevelDiscount, 2, MidpointRounding.AwayFromZero), 0m, subtotalAfterItems);
        var taxableBase = subtotalAfterItems - clampedDiscount;
        var tax = decimal.Round(taxableBase * (taxRatePercent / 100m), 2, MidpointRounding.AwayFromZero);

        Subtotal = subtotalAfterItems;
        DiscountAmount = clampedDiscount;
        TaxAmount = tax;
        TotalAmount = decimal.Round(taxableBase + tax, 2, MidpointRounding.AwayFromZero);
    }

    public void Issue(DateTime issuedAtUtc)
    {
        if (Status != InvoiceStatus.Draft)
        {
            throw new ConflictException($"Cannot issue an invoice in '{Status}' status.");
        }

        if (Items.Count == 0)
        {
            throw new BusinessRuleException("Cannot issue an invoice with no line items.");
        }

        Status = TotalAmount == 0m ? InvoiceStatus.Paid : InvoiceStatus.Issued;
        IssuedAtUtc = issuedAtUtc;
    }

    public void Void(string reason)
    {
        if (Status is InvoiceStatus.Voided or InvoiceStatus.Paid or InvoiceStatus.PartiallyPaid || PaidAmount > 0m)
        {
            throw new ConflictException("Cannot void an invoice that has recorded payments or is already voided.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new BusinessRuleException("A void reason is required.");
        }

        Status = InvoiceStatus.Voided;
        VoidReason = reason.Trim();
    }

    public Payment RecordPayment(decimal amount, PaymentMethod method, Guid recordedByUserId, DateTime paidAtUtc, string? referenceNumber, string? notes)
    {
        if (Status is InvoiceStatus.Draft or InvoiceStatus.Voided or InvoiceStatus.Paid)
        {
            throw new ConflictException($"Payments cannot be applied to an invoice in '{Status}' status.");
        }

        var normalizedAmount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (normalizedAmount <= 0m)
        {
            throw new BusinessRuleException("Payment amount must be greater than zero.");
        }

        if (normalizedAmount > OutstandingBalance)
        {
            throw new BusinessRuleException(
                $"Payment amount ({normalizedAmount:F2}) exceeds outstanding balance ({OutstandingBalance:F2}).",
                "overpayment_rejected");
        }

        var payment = new Payment
        {
            InvoiceId = Id,
            Amount = normalizedAmount,
            PaymentMethod = method,
            ReferenceNumber = referenceNumber?.Trim(),
            Notes = notes?.Trim(),
            PaidAtUtc = paidAtUtc,
            RecordedByUserId = recordedByUserId
        };

        Payments.Add(payment);
        PaidAmount = decimal.Round(PaidAmount + normalizedAmount, 2, MidpointRounding.AwayFromZero);
        Status = PaidAmount >= TotalAmount ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;

        return payment;
    }
}

public sealed class InvoiceItem : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public Guid? TreatmentItemId { get; set; }
    public Guid ProcedureId { get; set; }
    public string Description { get; set; } = string.Empty;
    public int? FdiCode { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal LineTotal { get; set; }

    public Invoice Invoice { get; set; } = null!;
    public TreatmentItem? TreatmentItem { get; set; }
    public Procedure Procedure { get; set; } = null!;
}

public sealed class Payment : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public DateTime PaidAtUtc { get; set; } = DateTime.UtcNow;
    public Guid RecordedByUserId { get; set; }

    public Invoice Invoice { get; set; } = null!;
}

public sealed class AuditLog : BaseEntity
{
    public Guid? UserId { get; set; }
    public string? UserEmail { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? IpAddress { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
