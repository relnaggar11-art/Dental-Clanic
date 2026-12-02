using System.Reflection;
using DentalClinic.API.Controllers;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DentalClinic.Tests.Architecture;

public sealed class CleanArchitectureTests
{
    private static readonly Assembly DomainAssembly = typeof(BaseEntity).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(IApplicationDbContext).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(DependencyInjection).Assembly;
    private static readonly Assembly ApiAssembly = typeof(PatientsController).Assembly;

    [Fact]
    public void Domain_ShouldNotDependOnOuterLayersOrEfCore()
    {
        var referenced = DomainAssembly.GetReferencedAssemblies().Select(a => a.Name).ToList();

        referenced.Should().NotContain(ApplicationAssembly.GetName().Name);
        referenced.Should().NotContain(InfrastructureAssembly.GetName().Name);
        referenced.Should().NotContain(ApiAssembly.GetName().Name);
        referenced.Should().NotContain(n => n != null && n.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase));
        referenced.Should().NotContain(n => n != null && n.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Application_ShouldNotDependOnInfrastructureOrApi()
    {
        var referenced = ApplicationAssembly.GetReferencedAssemblies().Select(a => a.Name).ToList();

        referenced.Should().NotContain(InfrastructureAssembly.GetName().Name);
        referenced.Should().NotContain(ApiAssembly.GetName().Name);
    }

    [Fact]
    public void Infrastructure_ShouldNotDependOnApi()
    {
        var referenced = InfrastructureAssembly.GetReferencedAssemblies().Select(a => a.Name).ToList();
        referenced.Should().NotContain(ApiAssembly.GetName().Name);
    }

    [Fact]
    public void AllApiControllers_ExceptAuth_ShouldRequireAuthorization()
    {
        var controllers = ApiAssembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract && t != typeof(AuthController))
            .ToList();

        controllers.Should().NotBeEmpty();

        foreach (var controller in controllers)
        {
            var hasControllerAuthorize = controller.GetCustomAttribute<AuthorizeAttribute>() is not null;
            var allActionsAuthorized = controller
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .All(m => m.GetCustomAttribute<AuthorizeAttribute>() is not null);

            (hasControllerAuthorize || allActionsAuthorized)
                .Should().BeTrue($"Controller '{controller.Name}' must enforce authorization.");
        }
    }
}
