using DentalClinic.Domain.Entities;
using DentalClinic.Domain.Enums;
using DentalClinic.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DentalClinic.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<DentalClinicDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var seedAdmin = services.GetRequiredService<IOptions<SeedAdminSettings>>().Value;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        if (dbContext.Database.IsRelational())
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }

        foreach (var roleName in ClinicRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole
                {
                    Name = roleName,
                    Description = $"{roleName} role"
                });
            }
        }

        if (!await dbContext.SurfaceCatalog.AnyAsync(cancellationToken))
        {
            dbContext.SurfaceCatalog.AddRange(DentalCatalogSeedData.GetSurfaces());
        }

        if (!await dbContext.ToothCatalog.AnyAsync(cancellationToken))
        {
            dbContext.ToothCatalog.AddRange(DentalCatalogSeedData.GetFdiTeeth());
        }

        if (!await dbContext.ClinicSettings.AnyAsync(cancellationToken))
        {
            dbContext.ClinicSettings.Add(new ClinicSettings
            {
                ClinicName = "DCMS Dental Clinic",
                DefaultSlotMinutes = 30,
                CurrencyCode = "EGP",
                TaxRatePercent = 0m
            });
        }

        if (!await dbContext.Procedures.AnyAsync(cancellationToken))
        {
            dbContext.Procedures.AddRange(DentalCatalogSeedData.GetDefaultProcedures());
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(seedAdmin.Email) && !string.IsNullOrWhiteSpace(seedAdmin.Password))
        {
            var existingAdmin = await userManager.FindByEmailAsync(seedAdmin.Email.Trim());
            if (existingAdmin is null)
            {
                var admin = new ApplicationUser
                {
                    FullName = string.IsNullOrWhiteSpace(seedAdmin.FullName) ? "Clinic Administrator" : seedAdmin.FullName.Trim(),
                    Email = seedAdmin.Email.Trim(),
                    UserName = string.IsNullOrWhiteSpace(seedAdmin.UserName) ? seedAdmin.Email.Trim() : seedAdmin.UserName.Trim(),
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow
                };

                var createResult = await userManager.CreateAsync(admin, seedAdmin.Password);
                if (createResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, ClinicRoles.Admin);
                    logger.LogInformation("Initial admin user seeded from configuration.");
                }
                else
                {
                    logger.LogWarning("Failed to seed initial admin user: {Errors}",
                        string.Join("; ", createResult.Errors.Select(e => e.Description)));
                }
            }
        }
    }
}
