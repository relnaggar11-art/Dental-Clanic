using DentalClinic.Application;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Domain.Enums;
using DentalClinic.Infrastructure;
using DentalClinic.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DentalClinic.Tests.Integration;

public sealed class IdentityAndSeedingIntegrationTests : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly TestCurrentUser _currentUser;

    public IdentityAndSeedingIntegrationTests()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "DentalClinic.API",
                ["Jwt:Audience"] = "DentalClinic.Client",
                ["Jwt:Key"] = "IntegrationTestSigningKey_AtLeast32CharactersLong!",
                ["Jwt:AccessTokenMinutes"] = "20",
                ["Jwt:RefreshTokenDays"] = "7",
                ["SeedAdmin:FullName"] = "Dr. Admin",
                ["SeedAdmin:Email"] = "admin@dcms.local",
                ["SeedAdmin:UserName"] = "admin",
                ["SeedAdmin:Password"] = "Admin@123456"
            })
            .Build();

        var dbName = $"IdentityTestDb_{Guid.NewGuid():N}";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<DentalClinicDbContext>(opts => opts.UseInMemoryDatabase(dbName));
        services.AddApplicationServices();
        services.AddInfrastructureServices(config);

        _currentUser = new TestCurrentUser();
        services.AddScoped<ICurrentUserService>(_ => _currentUser);

        _provider = services.BuildServiceProvider();
    }

    [Fact]
    public async Task SeederAndAuthFlow_ShouldSeedCatalogs_RotateRefreshTokens_RevokeReplay_AndProtectLastAdmin()
    {
        await DbSeeder.SeedAsync(_provider);

        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DentalClinicDbContext>();
        var auth = scope.ServiceProvider.GetRequiredService<IIdentityAuthService>();

        (await db.Roles.CountAsync()).Should().Be(4);
        (await db.ToothCatalog.CountAsync()).Should().Be(52);
        (await db.SurfaceCatalog.CountAsync()).Should().Be(8);
        (await db.Procedures.CountAsync()).Should().BeGreaterThanOrEqualTo(9);

        // 1. Login with seeded Admin
        var loginRes = await auth.LoginAsync(new LoginRequestDto("admin", "Admin@123456"));
        loginRes.User.Role.Should().Be(ClinicRoles.Admin);
        loginRes.AccessToken.Should().NotBeNullOrWhiteSpace();

        // 2. Refresh token rotates cleanly
        var refreshed = await auth.RefreshTokenAsync(new RefreshTokenRequestDto(loginRes.RefreshToken));
        refreshed.RefreshToken.Should().NotBe(loginRes.RefreshToken);

        // 3. Replaying already-used refresh token triggers family revocation & fails
        var replayAct = async () => await auth.RefreshTokenAsync(new RefreshTokenRequestDto(loginRes.RefreshToken));
        await replayAct.Should().ThrowAsync<UnauthorizedAccessException>();

        var revokedFollowup = async () => await auth.RefreshTokenAsync(new RefreshTokenRequestDto(refreshed.RefreshToken));
        await revokedFollowup.Should().ThrowAsync<UnauthorizedAccessException>();

        // 4. Last-admin self-deactivation guard
        var selfDeactivate = async () => await auth.SetUserActiveStatusAsync(loginRes.User.Id, false, loginRes.User.Id);
        await selfDeactivate.Should().ThrowAsync<BusinessRuleException>().Where(ex => ex.Code == "self_deactivation_forbidden");
    }

    public void Dispose() => _provider.Dispose();

    private sealed class TestCurrentUser : ICurrentUserService
    {
        public Guid? UserId => null;
        public string? Email => null;
        public string? Role => null;
        public Guid? DoctorId => null;
        public string? IpAddress => "127.0.0.1";
        public bool IsAuthenticated => false;
        public bool IsInRole(string role) => false;
    }
}
