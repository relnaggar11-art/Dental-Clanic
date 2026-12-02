using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Domain.Enums;

namespace DentalClinic.Application.Interfaces;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    string? Role { get; }
    Guid? DoctorId { get; }
    string? IpAddress { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string role);
}

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}

public interface IAuditService
{
    Task LogAsync(
        string action,
        string entityName,
        string? entityId,
        object? oldValues = null,
        object? newValues = null,
        Guid? overrideUserId = null,
        string? overrideEmail = null,
        CancellationToken cancellationToken = default);
}

public interface IFileStorageService
{
    Task<StoredFileResult> SaveValidatedFileAsync(
        Stream content,
        string originalFileName,
        string declaredContentType,
        long fileSizeBytes,
        CancellationToken cancellationToken = default);

    Task<Stream> OpenReadAsync(string storedFileName, CancellationToken cancellationToken = default);
    Task DeleteIfExistsAsync(string storedFileName, CancellationToken cancellationToken = default);
}

public sealed record StoredFileResult(
    string StoredFileName,
    string ContentType,
    long FileSizeBytes);

public interface IIdentityAuthService
{
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default);
    Task LogoutAsync(string refreshToken, Guid userId, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default);

    Task<PagedResult<UserSummaryDto>> GetUsersAsync(PaginationParams pagination, string? role, bool? isActive, CancellationToken cancellationToken = default);
    Task<UserSummaryDto> CreateUserAsync(CreateUserRequestDto request, CancellationToken cancellationToken = default);
    Task<UserSummaryDto> SetUserActiveStatusAsync(Guid targetUserId, bool isActive, Guid actingAdminId, CancellationToken cancellationToken = default);
    Task ResetUserPasswordAsync(Guid targetUserId, string newPassword, CancellationToken cancellationToken = default);
    Task<Guid> EnsureDoctorUserAsync(string fullName, string email, string userName, string password, string? phone, CancellationToken cancellationToken = default);
}
