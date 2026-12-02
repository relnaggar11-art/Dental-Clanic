using DentalClinic.API.Controllers;
using DentalClinic.Application;
using DentalClinic.Application.Features;
using DentalClinic.Infrastructure;
using DentalClinic.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace DentalClinic.Tests.Integration;

public sealed class DependencyInjectionResolutionTests
{
    [Fact]
    public void Container_ShouldResolveAllApplicationServicesAndApiControllersWithoutMissingRegistrations()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "DentalClinic.API",
                ["Jwt:Audience"] = "DentalClinic.Client",
                ["Jwt:Key"] = "DiValidationTestKey_MustBeAtLeast32CharsLong!",
                ["Storage:UploadsRootPath"] = Path.Combine(Path.GetTempPath(), "dcms-di-test")
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new StubEnv());
        services.AddDbContext<DentalClinicDbContext>(opts => opts.UseInMemoryDatabase($"DiTest_{Guid.NewGuid():N}"));
        services.AddApplicationServices();
        services.AddInfrastructureServices(config);

        var controllerTypes = typeof(PatientsController).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .ToList();

        foreach (var controllerType in controllerTypes)
        {
            services.AddScoped(controllerType);
        }

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });

        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;

        sp.GetRequiredService<IClinicSettingsService>().Should().NotBeNull();
        sp.GetRequiredService<IEmployeeService>().Should().NotBeNull();
        sp.GetRequiredService<IDoctorService>().Should().NotBeNull();
        sp.GetRequiredService<IPatientService>().Should().NotBeNull();
        sp.GetRequiredService<IPatientAttachmentService>().Should().NotBeNull();
        sp.GetRequiredService<IPatientTimelineService>().Should().NotBeNull();
        sp.GetRequiredService<IAppointmentService>().Should().NotBeNull();
        sp.GetRequiredService<IMedicalRecordService>().Should().NotBeNull();
        sp.GetRequiredService<IDentalChartService>().Should().NotBeNull();
        sp.GetRequiredService<IProcedureService>().Should().NotBeNull();
        sp.GetRequiredService<ITreatmentPlanService>().Should().NotBeNull();
        sp.GetRequiredService<IPrescriptionService>().Should().NotBeNull();
        sp.GetRequiredService<IBillingService>().Should().NotBeNull();
        sp.GetRequiredService<IReportService>().Should().NotBeNull();
        sp.GetRequiredService<IInventoryService>().Should().NotBeNull();

        foreach (var controllerType in controllerTypes)
        {
            sp.GetRequiredService(controllerType).Should().NotBeNull();
        }
    }

    private sealed class StubEnv : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "DentalClinic.API";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
