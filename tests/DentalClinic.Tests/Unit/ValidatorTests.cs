using DentalClinic.Application.DTOs;
using DentalClinic.Application.Validators;
using DentalClinic.Domain.Enums;
using FluentAssertions;

namespace DentalClinic.Tests.Unit;

public sealed class ValidatorTests
{
    [Fact]
    public void CreateAppointmentValidator_ShouldRejectInvalidDurations()
    {
        var validator = new CreateAppointmentRequestValidator();
        var dto = new CreateAppointmentRequestDto(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow.AddDays(1), 5, "Checkup", null);

        var result = validator.Validate(dto);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(dto.DurationMinutes));
    }

    [Fact]
    public void CreatePatientValidator_ShouldRejectFutureBirthDate()
    {
        var validator = new CreatePatientRequestValidator();
        var dto = new CreatePatientRequestDto(
            "Test Patient", "+201000000000", "invalid-email", null,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)), Gender.Male,
            null, null, null, null, null, null, null);

        var result = validator.Validate(dto);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(dto.DateOfBirth));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(dto.Email));
    }

    [Fact]
    public void CreatePaymentValidator_ShouldRejectNonPositiveAmount()
    {
        var validator = new CreatePaymentRequestValidator();
        var dto = new CreatePaymentRequestDto(Guid.NewGuid(), 0m, PaymentMethod.Cash, null, null);

        var result = validator.Validate(dto);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void CreateUserValidator_ShouldRejectUnknownRole()
    {
        var validator = new CreateUserRequestValidator();
        var dto = new CreateUserRequestDto("User", "user@clinic.local", "user1", "Password123", "SuperHacker", null);

        var result = validator.Validate(dto);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(dto.Role));
    }
}
