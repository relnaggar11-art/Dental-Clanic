using DentalClinic.Application.DTOs;
using DentalClinic.Domain.Enums;
using FluentValidation;

namespace DentalClinic.Application.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequestDto>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.EmailOrUserName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequestDto>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(x => x.UserName).NotEmpty().MinimumLength(3).MaximumLength(60);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.Role).Must(r => ClinicRoles.All.Contains(r)).WithMessage("Invalid clinic role.");
    }
}

public sealed class CreateDoctorRequestValidator : AbstractValidator<CreateDoctorRequestDto>
{
    public CreateDoctorRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(x => x.UserName).NotEmpty().MinimumLength(3).MaximumLength(60);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.Specialization).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LicenseNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ConsultationFee).GreaterThanOrEqualTo(0m);
    }
}

public sealed class CreatePatientRequestValidator : AbstractValidator<CreatePatientRequestDto>
{
    public CreatePatientRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.DateOfBirth).LessThanOrEqualTo(DateOnly.FromDateTime(DateTime.UtcNow));
        RuleFor(x => x.Gender).IsInEnum();
    }
}

public sealed class UpdatePatientRequestValidator : AbstractValidator<UpdatePatientRequestDto>
{
    public UpdatePatientRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.DateOfBirth).LessThanOrEqualTo(DateOnly.FromDateTime(DateTime.UtcNow));
        RuleFor(x => x.Gender).IsInEnum();
    }
}

public sealed class CreateAppointmentRequestValidator : AbstractValidator<CreateAppointmentRequestDto>
{
    public CreateAppointmentRequestValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.DurationMinutes).InclusiveBetween(10, 240);
    }
}

public sealed class CreateMedicalRecordRequestValidator : AbstractValidator<CreateMedicalRecordRequestDto>
{
    public CreateMedicalRecordRequestValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.ChiefComplaint).NotEmpty().MaximumLength(500);
        RuleForEach(x => x.Diagnoses).ChildRules(d =>
        {
            d.RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        });
    }
}

public sealed class RecordToothConditionRequestValidator : AbstractValidator<RecordToothConditionRequestDto>
{
    public RecordToothConditionRequestValidator()
    {
        RuleFor(x => x.FdiToothCode).InclusiveBetween(11, 85);
        RuleFor(x => x.ConditionType).IsInEnum();
        RuleFor(x => x.ConditionStatus).IsInEnum();
    }
}

public sealed class CreateTreatmentPlanRequestValidator : AbstractValidator<CreateTreatmentPlanRequestDto>
{
    public CreateTreatmentPlanRequestValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProcedureId).NotEmpty();
            item.RuleFor(i => i.Quantity).GreaterThanOrEqualTo(1);
            item.RuleFor(i => i.DiscountAmount).GreaterThanOrEqualTo(0m);
        });
    }
}

public sealed class CreatePrescriptionRequestValidator : AbstractValidator<CreatePrescriptionRequestDto>
{
    public CreatePrescriptionRequestValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.MedicationName).NotEmpty().MaximumLength(150);
            item.RuleFor(i => i.Dosage).NotEmpty().MaximumLength(100);
            item.RuleFor(i => i.Frequency).NotEmpty().MaximumLength(100);
            item.RuleFor(i => i.Duration).NotEmpty().MaximumLength(100);
        });
    }
}

public sealed class CreateInvoiceRequestValidator : AbstractValidator<CreateInvoiceRequestDto>
{
    public CreateInvoiceRequestValidator()
    {
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.InvoiceDiscountAmount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Items).NotEmpty();
    }
}

public sealed class CreatePaymentRequestValidator : AbstractValidator<CreatePaymentRequestDto>
{
    public CreatePaymentRequestValidator()
    {
        RuleFor(x => x.InvoiceId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.PaymentMethod).IsInEnum();
    }
}

public sealed class CreateInventoryItemRequestValidator : AbstractValidator<CreateInventoryItemRequestDto>
{
    public CreateInventoryItemRequestValidator()
    {
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Unit).NotEmpty().MaximumLength(30);
        RuleFor(x => x.InitialQuantity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ReorderLevel).GreaterThanOrEqualTo(0);
        RuleFor(x => x.UnitCost).GreaterThanOrEqualTo(0m);
    }
}

public sealed class AdjustInventoryStockRequestValidator : AbstractValidator<AdjustInventoryStockRequestDto>
{
    public AdjustInventoryStockRequestValidator()
    {
        RuleFor(x => x.TransactionType).IsInEnum();
        RuleFor(x => x.QuantityDelta).NotEqual(0);
    }
}
