using DentalClinic.Domain.Common;
using DentalClinic.Domain.Entities;
using DentalClinic.Domain.Enums;
using FluentAssertions;

namespace DentalClinic.Tests.Unit;

public sealed class DomainRulesTests
{
    [Fact]
    public void Appointment_TransitionStatus_ShouldFollowValidStateMachine()
    {
        var apt = new Appointment
        {
            StartTimeUtc = DateTime.UtcNow.AddDays(1),
            EndTimeUtc = DateTime.UtcNow.AddDays(1).AddMinutes(30),
            DurationMinutes = 30
        };

        apt.Status.Should().Be(AppointmentStatus.Scheduled);
        apt.TransitionStatus(AppointmentStatus.Confirmed);
        apt.TransitionStatus(AppointmentStatus.CheckedIn);
        apt.TransitionStatus(AppointmentStatus.Completed);
        apt.Status.Should().Be(AppointmentStatus.Completed);

        var act = () => apt.TransitionStatus(AppointmentStatus.Cancelled, "Too late");
        act.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void Appointment_CancelWithoutReason_ShouldThrowBusinessRuleException()
    {
        var apt = new Appointment();
        var act = () => apt.TransitionStatus(AppointmentStatus.Cancelled, "   ");
        act.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void MedicalRecord_AfterFinalization_ShouldRejectDraftUpdates()
    {
        var record = new MedicalRecord { ChiefComplaint = "Toothache" };
        record.UpdateDraft("Severe molar pain", "Deep caries on 36", "Needs endo");
        record.FinalizeRecord(DateTime.UtcNow);

        record.IsFinalized.Should().BeTrue();
        var act = () => record.UpdateDraft("Edited", null, null);
        act.Should().Throw<ConflictException>();
    }

    [Fact]
    public void TreatmentPlan_MarkCompleted_ShouldFailWhenItemsArePending()
    {
        var plan = new TreatmentPlan
        {
            Title = "Restorative Plan",
            Items =
            [
                new TreatmentItem { UnitPriceSnapshot = 500m, Quantity = 1, Status = TreatmentItemStatus.Completed },
                new TreatmentItem { UnitPriceSnapshot = 1000m, Quantity = 1, Status = TreatmentItemStatus.Pending }
            ]
        };

        plan.CompletionPercentage.Should().Be(50m);
        plan.EstimatedTotal.Should().Be(1500m);

        var act = () => plan.MarkCompleted();
        act.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void Invoice_PartialAndFullPayments_ShouldUpdateStatusAndRejectOverpayment()
    {
        var invoice = new Invoice
        {
            InvoiceNumber = "INV-001",
            Items =
            [
                new InvoiceItem { Description = "Crown", Quantity = 1, UnitPrice = 2000m, DiscountAmount = 200m, LineTotal = 1800m }
            ]
        };

        invoice.RecalculateTotals(invoiceLevelDiscount: 0m, taxRatePercent: 10m);
        invoice.Subtotal.Should().Be(1800m);
        invoice.TaxAmount.Should().Be(180m);
        invoice.TotalAmount.Should().Be(1980m);

        invoice.Issue(DateTime.UtcNow);
        invoice.Status.Should().Be(InvoiceStatus.Issued);

        invoice.RecordPayment(1000m, PaymentMethod.Cash, Guid.NewGuid(), DateTime.UtcNow, null, null);
        invoice.Status.Should().Be(InvoiceStatus.PartiallyPaid);
        invoice.OutstandingBalance.Should().Be(980m);

        var voidAct = () => invoice.Void("Mistake");
        voidAct.Should().Throw<ConflictException>();

        var overpayAct = () => invoice.RecordPayment(981m, PaymentMethod.Card, Guid.NewGuid(), DateTime.UtcNow, "REF1", null);
        overpayAct.Should().Throw<BusinessRuleException>();

        invoice.RecordPayment(980m, PaymentMethod.Card, Guid.NewGuid(), DateTime.UtcNow, "REF2", null);
        invoice.Status.Should().Be(InvoiceStatus.Paid);
        invoice.OutstandingBalance.Should().Be(0m);
    }
}
