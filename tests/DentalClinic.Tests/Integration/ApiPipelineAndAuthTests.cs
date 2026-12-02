using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using DentalClinic.API.Controllers;
using DentalClinic.API.Filters;
using DentalClinic.API.Middleware;
using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Features;
using DentalClinic.Application.Validators;
using DentalClinic.Domain.Common;
using DentalClinic.Domain.Enums;
using DentalClinic.Infrastructure.Identity;
using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace DentalClinic.Tests.Integration;

public sealed class ApiPipelineAndAuthTests
{
    [Theory]
    [InlineData(typeof(NotFoundException), StatusCodes.Status404NotFound)]
    [InlineData(typeof(ConflictException), StatusCodes.Status409Conflict)]
    [InlineData(typeof(ForbiddenAccessException), StatusCodes.Status403Forbidden)]
    [InlineData(typeof(UnauthorizedAccessException), StatusCodes.Status401Unauthorized)]
    [InlineData(typeof(BusinessRuleException), StatusCodes.Status422UnprocessableEntity)]
    public async Task GlobalExceptionMiddleware_ShouldMapExceptionsToProblemDetails(Type exceptionType, int expectedStatus)
    {
        Exception exceptionToThrow = exceptionType.Name switch
        {
            nameof(NotFoundException) => new NotFoundException("Patient", Guid.NewGuid()),
            nameof(ConflictException) => new ConflictException("Slot conflict"),
            nameof(ForbiddenAccessException) => new ForbiddenAccessException(),
            nameof(UnauthorizedAccessException) => new UnauthorizedAccessException("Bad token"),
            nameof(BusinessRuleException) => new BusinessRuleException("Overpayment"),
            _ => new InvalidOperationException("Unexpected")
        };

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.Request.Path = "/api/test";

        var middleware = new GlobalExceptionMiddleware(
            _ => throw exceptionToThrow,
            NullLogger<GlobalExceptionMiddleware>.Instance,
            new StubHostEnvironment("Production"));

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(expectedStatus);
        context.Response.ContentType.Should().StartWith("application/problem+json");

        context.Response.Body.Position = 0;
        var payload = await JsonSerializer.DeserializeAsync<JsonElement>(context.Response.Body);
        payload.GetProperty("status").GetInt32().Should().Be(expectedStatus);
    }

    [Fact]
    public async Task GlobalExceptionMiddleware_ShouldHideInternalDetailsInProduction()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new GlobalExceptionMiddleware(
            _ => throw new InvalidOperationException("Sensitive SQL connection error"),
            NullLogger<GlobalExceptionMiddleware>.Instance,
            new StubHostEnvironment("Production"));

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        var body = await reader.ReadToEndAsync();
        body.Should().NotContain("Sensitive SQL connection error");
    }

    [Fact]
    public async Task FluentValidationActionFilter_ShouldThrowValidationExceptionOnInvalidDto()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IValidator<CreatePaymentRequestDto>, CreatePaymentRequestValidator>();
        var sp = services.BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = sp };
        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        var executingContext = new ActionExecutingContext(
            actionContext,
            [],
            new Dictionary<string, object?> { ["request"] = new CreatePaymentRequestDto(Guid.Empty, -10m, PaymentMethod.Cash, null, null) },
            controller: new object());

        var filter = new FluentValidationActionFilter();
        var act = async () => await filter.OnActionExecutionAsync(executingContext, () => Task.FromResult<ActionExecutedContext>(null!));

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public void TokenService_ShouldEmbedRoleAndDoctorClaims_AndHashTokensDeterministically()
    {
        var jwtOptions = Options.Create(new JwtSettings
        {
            Issuer = "DentalClinic.API",
            Audience = "DentalClinic.Client",
            Key = "SuperSecretUnitTestKey_MustBeAtLeast32CharsLong!",
            AccessTokenMinutes = 20,
            RefreshTokenDays = 7
        });

        var tokenService = new TokenService(jwtOptions);
        var doctorId = Guid.NewGuid();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "doc@clinic.local",
            FullName = "Dr. Khaled"
        };

        var (accessToken, expiresAt) = tokenService.CreateAccessToken(user, ClinicRoles.Doctor, doctorId);
        expiresAt.Should().BeAfter(DateTime.UtcNow);

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
        parsed.Claims.Should().Contain(c => c.Type == ClaimTypes.Role && c.Value == ClinicRoles.Doctor);
        parsed.Claims.Should().Contain(c => c.Type == "doctor_id" && c.Value == doctorId.ToString());

        var rawRefresh = tokenService.GenerateRefreshToken();
        tokenService.HashToken(rawRefresh).Should().Be(tokenService.HashToken(rawRefresh));
        tokenService.HashToken(rawRefresh).Should().NotBe(rawRefresh);
    }

    [Fact]
    public async Task PatientsController_Create_ShouldReturnCreatedAtAction()
    {
        var patientService = Substitute.For<IPatientService>();
        var attachmentService = Substitute.For<IPatientAttachmentService>();
        var timelineService = Substitute.For<IPatientTimelineService>();
        var createdId = Guid.NewGuid();
        var dto = new PatientDetailDto(
            createdId, "PAT-000001", "Nour Ali", "+201000000001", null, null,
            new DateOnly(1998, 1, 1), 28, Gender.Female, null, null, null, null, null, null, null, 0, 0, 0, 0m, DateTime.UtcNow);

        patientService.CreateAsync(Arg.Any<CreatePatientRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(dto);

        var controller = new PatientsController(patientService, attachmentService, timelineService);
        var result = await controller.Create(
            new CreatePatientRequestDto("Nour Ali", "+201000000001", null, null, new DateOnly(1998, 1, 1), Gender.Female, null, null, null, null, null, null, null),
            CancellationToken.None);

        var created = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.ActionName.Should().Be(nameof(PatientsController.GetById));
        created.Value.Should().Be(dto);
    }

    private sealed class StubHostEnvironment(string env) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = env;
        public string ApplicationName { get; set; } = "DentalClinic.API";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
