using System.Text.Json;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Entities;

namespace DentalClinic.Infrastructure.Services;

public sealed class AuditService : IAuditService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTime;

    public AuditService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTime)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task LogAsync(
        string action,
        string entityName,
        string? entityId,
        object? oldValues = null,
        object? newValues = null,
        Guid? overrideUserId = null,
        string? overrideEmail = null,
        CancellationToken cancellationToken = default)
    {
        var log = new AuditLog
        {
            UserId = overrideUserId ?? _currentUser.UserId,
            UserEmail = overrideEmail ?? _currentUser.Email,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            OldValuesJson = oldValues is null ? null : JsonSerializer.Serialize(oldValues),
            NewValuesJson = newValues is null ? null : JsonSerializer.Serialize(newValues),
            IpAddress = _currentUser.IpAddress,
            OccurredAtUtc = _dateTime.UtcNow
        };

        _dbContext.AuditLogs.Add(log);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
