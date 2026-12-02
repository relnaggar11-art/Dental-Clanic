using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Domain.Enums;
using DentalClinic.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DentalClinic.Infrastructure.Identity;

public sealed class IdentityAuthService : IIdentityAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly DentalClinicDbContext _dbContext;
    private readonly ITokenService _tokenService;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTime;
    private readonly IAuditService _auditService;
    private readonly JwtSettings _jwtSettings;

    public IdentityAuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        DentalClinicDbContext dbContext,
        ITokenService tokenService,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTime,
        IAuditService auditService,
        IOptions<JwtSettings> jwtOptions)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _dbContext = dbContext;
        _tokenService = tokenService;
        _currentUser = currentUser;
        _dateTime = dateTime;
        _auditService = auditService;
        _jwtSettings = jwtOptions.Value;
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalized = request.EmailOrUserName.Trim();
        var user = await _userManager.FindByEmailAsync(normalized)
                   ?? await _userManager.FindByNameAsync(normalized);

        if (user is null)
        {
            await _auditService.LogAsync("LoginFailed", "ApplicationUser", normalized, null, new { Reason = "UserNotFound" }, cancellationToken: cancellationToken);
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        if (!user.IsActive)
        {
            await _auditService.LogAsync("LoginBlockedInactive", "ApplicationUser", user.Id.ToString(), null, null, user.Id, user.Email, cancellationToken);
            throw new UnauthorizedAccessException("This user account has been deactivated.");
        }

        var signInResult = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (signInResult.IsLockedOut)
        {
            await _auditService.LogAsync("LoginLockedOut", "ApplicationUser", user.Id.ToString(), null, null, user.Id, user.Email, cancellationToken);
            throw new BusinessRuleException("Account is temporarily locked due to multiple failed login attempts.", "account_locked");
        }

        if (!signInResult.Succeeded)
        {
            await _auditService.LogAsync("LoginFailed", "ApplicationUser", user.Id.ToString(), null, new { Reason = "InvalidPassword" }, user.Id, user.Email, cancellationToken);
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var primaryRole = roles.FirstOrDefault() ?? throw new UnauthorizedAccessException("User has no assigned role.");
        var doctorId = await ResolveDoctorIdAsync(user.Id, cancellationToken);

        var (accessToken, expiresAtUtc) = _tokenService.CreateAccessToken(user, primaryRole, doctorId);
        var rawRefreshToken = _tokenService.GenerateRefreshToken();
        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = _tokenService.HashToken(rawRefreshToken),
            TokenFamilyId = Guid.NewGuid(),
            CreatedAtUtc = _dateTime.UtcNow,
            ExpiresAtUtc = _dateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenDays <= 0 ? 7 : _jwtSettings.RefreshTokenDays),
            CreatedByIp = _currentUser.IpAddress
        };

        user.LastLoginAtUtc = _dateTime.UtcNow;
        _dbContext.RefreshTokens.Add(refreshTokenEntity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync("LoginSucceeded", "ApplicationUser", user.Id.ToString(), null, new { Role = primaryRole }, user.Id, user.Email, cancellationToken);

        return new AuthResponseDto(
            accessToken,
            expiresAtUtc,
            rawRefreshToken,
            new AuthenticatedUserDto(user.Id, user.FullName, user.Email ?? string.Empty, user.UserName ?? string.Empty, primaryRole, doctorId));
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default)
    {
        var tokenHash = _tokenService.HashToken(request.RefreshToken);
        var existingToken = await _dbContext.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null)
        {
            throw new UnauthorizedAccessException("Invalid refresh token.");
        }

        var now = _dateTime.UtcNow;

        // Reuse detection: if an already-revoked refresh token is presented, revoke the entire token family.
        if (existingToken.IsRevoked)
        {
            var familyTokens = await _dbContext.RefreshTokens
                .Where(t => t.TokenFamilyId == existingToken.TokenFamilyId && t.RevokedAtUtc == null)
                .ToListAsync(cancellationToken);

            foreach (var token in familyTokens)
            {
                token.RevokedAtUtc = now;
                token.RevokedByIp = _currentUser.IpAddress;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await _auditService.LogAsync("RefreshTokenReuseDetected", "RefreshToken", existingToken.TokenFamilyId.ToString(), null, null, existingToken.UserId, existingToken.User.Email, cancellationToken);
            throw new UnauthorizedAccessException("Refresh token is no longer valid.");
        }

        if (existingToken.IsExpired(now) || !existingToken.User.IsActive)
        {
            throw new UnauthorizedAccessException("Refresh token has expired or account is inactive.");
        }

        var roles = await _userManager.GetRolesAsync(existingToken.User);
        var primaryRole = roles.FirstOrDefault() ?? throw new UnauthorizedAccessException("User has no assigned role.");
        var doctorId = await ResolveDoctorIdAsync(existingToken.UserId, cancellationToken);

        var newRawRefresh = _tokenService.GenerateRefreshToken();
        var newHash = _tokenService.HashToken(newRawRefresh);

        existingToken.RevokedAtUtc = now;
        existingToken.RevokedByIp = _currentUser.IpAddress;
        existingToken.ReplacedByTokenHash = newHash;

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = existingToken.UserId,
            TokenHash = newHash,
            TokenFamilyId = existingToken.TokenFamilyId,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(_jwtSettings.RefreshTokenDays <= 0 ? 7 : _jwtSettings.RefreshTokenDays),
            CreatedByIp = _currentUser.IpAddress
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        var (accessToken, expiresAtUtc) = _tokenService.CreateAccessToken(existingToken.User, primaryRole, doctorId);

        return new AuthResponseDto(
            accessToken,
            expiresAtUtc,
            newRawRefresh,
            new AuthenticatedUserDto(
                existingToken.User.Id,
                existingToken.User.FullName,
                existingToken.User.Email ?? string.Empty,
                existingToken.User.UserName ?? string.Empty,
                primaryRole,
                doctorId));
    }

    public async Task LogoutAsync(string refreshToken, Guid userId, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var tokenHash = _tokenService.HashToken(refreshToken);
            var token = await _dbContext.RefreshTokens
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash && t.UserId == userId, cancellationToken);

            if (token is not null && !token.IsRevoked)
            {
                token.RevokedAtUtc = _dateTime.UtcNow;
                token.RevokedByIp = _currentUser.IpAddress;
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        await _auditService.LogAsync("Logout", "ApplicationUser", userId.ToString(), cancellationToken: cancellationToken);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException(nameof(ApplicationUser), userId);

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            throw new BusinessRuleException(string.Join("; ", result.Errors.Select(e => e.Description)), "password_change_failed");
        }

        await RevokeAllActiveTokensForUserAsync(userId, cancellationToken);
        await _auditService.LogAsync("PasswordChanged", "ApplicationUser", userId.ToString(), cancellationToken: cancellationToken);
    }

    public async Task<PagedResult<UserSummaryDto>> GetUsersAsync(PaginationParams pagination, string? role, bool? isActive, CancellationToken cancellationToken = default)
    {
        var query = from u in _dbContext.Users.AsNoTracking()
                    join ur in _dbContext.UserRoles.AsNoTracking() on u.Id equals ur.UserId
                    join r in _dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
                    join d in _dbContext.Doctors.AsNoTracking() on u.Id equals d.UserId into doctorJoin
                    from doc in doctorJoin.DefaultIfEmpty()
                    select new
                    {
                        u.Id,
                        u.FullName,
                        u.Email,
                        u.UserName,
                        RoleName = r.Name ?? string.Empty,
                        u.IsActive,
                        u.CreatedAtUtc,
                        u.LastLoginAtUtc,
                        DoctorId = (Guid?)doc.Id
                    };

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim();
            query = query.Where(x =>
                x.FullName.Contains(term) ||
                (x.Email != null && x.Email.Contains(term)) ||
                (x.UserName != null && x.UserName.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            query = query.Where(x => x.RoleName == role);
        }

        if (isActive.HasValue)
        {
            query = query.Where(x => x.IsActive == isActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        query = pagination.IsDescending
            ? query.OrderByDescending(x => x.CreatedAtUtc)
            : query.OrderBy(x => x.FullName);

        var items = await query
            .Skip((pagination.NormalizedPageNumber - 1) * pagination.NormalizedPageSize)
            .Take(pagination.NormalizedPageSize)
            .Select(x => new UserSummaryDto(
                x.Id,
                x.FullName,
                x.Email ?? string.Empty,
                x.UserName ?? string.Empty,
                x.RoleName,
                x.IsActive,
                x.CreatedAtUtc,
                x.LastLoginAtUtc,
                x.DoctorId))
            .ToListAsync(cancellationToken);

        return new PagedResult<UserSummaryDto>(items, pagination.NormalizedPageNumber, pagination.NormalizedPageSize, totalCount);
    }

    public async Task<UserSummaryDto> CreateUserAsync(CreateUserRequestDto request, CancellationToken cancellationToken = default)
    {
        if (!ClinicRoles.All.Contains(request.Role))
        {
            throw new BusinessRuleException($"Invalid role '{request.Role}'.");
        }

        var userId = await CreateUserInternalAsync(request.FullName, request.Email, request.UserName, request.Password, request.Role, request.Phone, cancellationToken);
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException(nameof(ApplicationUser), userId);

        await _auditService.LogAsync("UserCreated", "ApplicationUser", user.Id.ToString(), null, new { user.Email, request.Role }, cancellationToken: cancellationToken);

        return new UserSummaryDto(user.Id, user.FullName, user.Email ?? string.Empty, user.UserName ?? string.Empty, request.Role, user.IsActive, user.CreatedAtUtc, user.LastLoginAtUtc, null);
    }

    public async Task<UserSummaryDto> SetUserActiveStatusAsync(Guid targetUserId, bool isActive, Guid actingAdminId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(targetUserId.ToString())
            ?? throw new NotFoundException(nameof(ApplicationUser), targetUserId);

        var roles = await _userManager.GetRolesAsync(user);
        var primaryRole = roles.FirstOrDefault() ?? string.Empty;

        if (!isActive && primaryRole == ClinicRoles.Admin)
        {
            if (targetUserId == actingAdminId)
            {
                throw new BusinessRuleException("Administrators cannot deactivate their own account.", "self_deactivation_forbidden");
            }

            var activeAdminsCount = await (from u in _dbContext.Users
                                           join ur in _dbContext.UserRoles on u.Id equals ur.UserId
                                           join r in _dbContext.Roles on ur.RoleId equals r.Id
                                           where r.Name == ClinicRoles.Admin && u.IsActive
                                           select u.Id).CountAsync(cancellationToken);

            if (activeAdminsCount <= 1)
            {
                throw new BusinessRuleException("Cannot deactivate the last active administrator.", "last_admin_protected");
            }
        }

        var oldState = user.IsActive;
        user.IsActive = isActive;
        await _userManager.UpdateAsync(user);

        if (!isActive)
        {
            await RevokeAllActiveTokensForUserAsync(targetUserId, cancellationToken);
        }

        await _auditService.LogAsync("UserStatusChanged", "ApplicationUser", user.Id.ToString(), new { IsActive = oldState }, new { IsActive = isActive }, cancellationToken: cancellationToken);

        var doctorId = await ResolveDoctorIdAsync(user.Id, cancellationToken);
        return new UserSummaryDto(user.Id, user.FullName, user.Email ?? string.Empty, user.UserName ?? string.Empty, primaryRole, user.IsActive, user.CreatedAtUtc, user.LastLoginAtUtc, doctorId);
    }

    public async Task ResetUserPasswordAsync(Guid targetUserId, string newPassword, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(targetUserId.ToString())
            ?? throw new NotFoundException(nameof(ApplicationUser), targetUserId);

        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, resetToken, newPassword);
        if (!result.Succeeded)
        {
            throw new BusinessRuleException(string.Join("; ", result.Errors.Select(e => e.Description)), "password_reset_failed");
        }

        await RevokeAllActiveTokensForUserAsync(targetUserId, cancellationToken);
        await _auditService.LogAsync("AdminPasswordReset", "ApplicationUser", user.Id.ToString(), cancellationToken: cancellationToken);
    }

    public Task<Guid> EnsureDoctorUserAsync(string fullName, string email, string userName, string password, string? phone, CancellationToken cancellationToken = default) =>
        CreateUserInternalAsync(fullName, email, userName, password, ClinicRoles.Doctor, phone, cancellationToken);

    private async Task<Guid> CreateUserInternalAsync(
        string fullName,
        string email,
        string userName,
        string password,
        string role,
        string? phone,
        CancellationToken cancellationToken)
    {
        if (await _userManager.FindByEmailAsync(email.Trim()) is not null)
        {
            throw new ConflictException($"Email '{email}' is already registered.");
        }

        if (await _userManager.FindByNameAsync(userName.Trim()) is not null)
        {
            throw new ConflictException($"Username '{userName}' is already taken.");
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            FullName = fullName.Trim(),
            Email = email.Trim(),
            UserName = userName.Trim(),
            PhoneNumber = phone?.Trim(),
            EmailConfirmed = true,
            IsActive = true,
            CreatedAtUtc = _dateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            throw new BusinessRuleException(string.Join("; ", createResult.Errors.Select(e => e.Description)), "user_creation_failed");
        }

        var roleResult = await _userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            throw new BusinessRuleException(string.Join("; ", roleResult.Errors.Select(e => e.Description)), "role_assignment_failed");
        }

        return user.Id;
    }

    private async Task<Guid?> ResolveDoctorIdAsync(Guid userId, CancellationToken cancellationToken) =>
        await _dbContext.Doctors.AsNoTracking()
            .Where(d => d.UserId == userId)
            .Select(d => (Guid?)d.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task RevokeAllActiveTokensForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = _dateTime.UtcNow;
        var activeTokens = await _dbContext.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = now;
            token.RevokedByIp = _currentUser.IpAddress;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
