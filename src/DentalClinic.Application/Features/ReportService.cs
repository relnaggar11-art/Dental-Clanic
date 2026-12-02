using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Application.Features;

public interface IReportService
{
    Task<DashboardReportDto> GetDashboardAsync(CancellationToken cancellationToken = default);
    Task<RevenueReportDto> GetRevenueReportAsync(string granularity, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DoctorPerformanceItemDto>> GetDoctorPerformanceAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default);
    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(PaginationParams pagination, string? entityName, string? action, CancellationToken cancellationToken = default);
}

public sealed class ReportService : IReportService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public ReportService(IApplicationDbContext db, ICurrentUserService currentUser, IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<DashboardReportDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var todayStart = now.Date;
        var todayEnd = todayStart.AddDays(1);

        var totalPatients = await _db.Patients.AsNoTracking().CountAsync(cancellationToken);
        var newPatientsThisMonth = await _db.Patients.AsNoTracking()
            .CountAsync(p => p.CreatedAtUtc >= monthStart, cancellationToken);

        var aptQuery = _db.Appointments.AsNoTracking()
            .Where(a => a.StartTimeUtc >= todayStart && a.StartTimeUtc < todayEnd);

        if (_currentUser.IsInRole(ClinicRoles.Doctor) && _currentUser.DoctorId.HasValue)
        {
            aptQuery = aptQuery.Where(a => a.DoctorId == _currentUser.DoctorId.Value);
        }

        var todayStatuses = await aptQuery.Select(a => a.Status).ToListAsync(cancellationToken);

        decimal? billedThisMonth = null;
        decimal? collectedThisMonth = null;
        decimal? outstandingReceivables = null;

        if (_currentUser.IsInRole(ClinicRoles.Admin) || _currentUser.IsInRole(ClinicRoles.Accountant))
        {
            billedThisMonth = await _db.Invoices.AsNoTracking()
                .Where(i => i.Status != InvoiceStatus.Draft && i.Status != InvoiceStatus.Voided && i.IssuedAtUtc >= monthStart)
                .SumAsync(i => (decimal?)i.TotalAmount, cancellationToken) ?? 0m;

            collectedThisMonth = await _db.Payments.AsNoTracking()
                .Where(p => p.PaidAtUtc >= monthStart)
                .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;

            outstandingReceivables = await _db.Invoices.AsNoTracking()
                .Where(i => i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid)
                .SumAsync(i => (decimal?)(i.TotalAmount - i.PaidAmount), cancellationToken) ?? 0m;
        }

        return new DashboardReportDto(
            totalPatients,
            newPatientsThisMonth,
            todayStatuses.Count,
            todayStatuses.Count(s => s is AppointmentStatus.Scheduled or AppointmentStatus.Confirmed),
            todayStatuses.Count(s => s == AppointmentStatus.CheckedIn),
            todayStatuses.Count(s => s == AppointmentStatus.Completed),
            todayStatuses.Count(s => s is AppointmentStatus.Cancelled or AppointmentStatus.NoShow),
            billedThisMonth,
            collectedThisMonth,
            outstandingReceivables);
    }

    public async Task<RevenueReportDto> GetRevenueReportAsync(string granularity, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var isYearly = string.Equals(granularity, "yearly", StringComparison.OrdinalIgnoreCase);
        var from = fromUtc ?? (isYearly ? new DateTime(now.Year - 4, 1, 1, 0, 0, 0, DateTimeKind.Utc) : new DateTime(now.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var to = toUtc ?? now;

        var invoices = await _db.Invoices.AsNoTracking()
            .Where(i => i.Status != InvoiceStatus.Draft
                        && i.Status != InvoiceStatus.Voided
                        && i.IssuedAtUtc != null
                        && i.IssuedAtUtc >= from
                        && i.IssuedAtUtc <= to)
            .Select(i => new { IssuedAt = i.IssuedAtUtc!.Value, i.TotalAmount, i.PaidAmount })
            .ToListAsync(cancellationToken);

        var payments = await _db.Payments.AsNoTracking()
            .Where(p => p.PaidAtUtc >= from && p.PaidAtUtc <= to)
            .Select(p => new { p.PaidAtUtc, p.Amount, p.PaymentMethod })
            .ToListAsync(cancellationToken);

        var invGroups = invoices
            .GroupBy(i => isYearly ? (i.IssuedAt.Year, (int?)null) : (i.IssuedAt.Year, (int?)i.IssuedAt.Month))
            .ToDictionary(g => g.Key, g => (Billed: g.Sum(x => x.TotalAmount), Count: g.Count()));

        var payGroups = payments
            .GroupBy(p => isYearly ? (p.PaidAtUtc.Year, (int?)null) : (p.PaidAtUtc.Year, (int?)p.PaidAtUtc.Month))
            .ToDictionary(g => g.Key, g => (Collected: g.Sum(x => x.Amount), Count: g.Count()));

        var allKeys = invGroups.Keys.Union(payGroups.Keys)
            .OrderBy(k => k.Year).ThenBy(k => k.Item2 ?? 0)
            .ToList();

        var periods = allKeys.Select(k =>
        {
            invGroups.TryGetValue(k, out var inv);
            payGroups.TryGetValue(k, out var pay);
            var label = isYearly ? $"{k.Year}" : $"{k.Year}-{k.Item2:D2}";
            return new RevenuePeriodItemDto(k.Year, k.Item2, label, inv.Billed, pay.Collected, inv.Count, pay.Count);
        }).ToList();

        var byMethod = payments
            .GroupBy(p => p.PaymentMethod)
            .Select(g => new PaymentMethodBreakdownDto(g.Key, g.Sum(x => x.Amount), g.Count()))
            .OrderByDescending(x => x.TotalAmount)
            .ToList();

        var totalBilled = invoices.Sum(i => i.TotalAmount);
        var totalCollected = payments.Sum(p => p.Amount);
        var totalOutstanding = invoices.Sum(i => Math.Max(0m, i.TotalAmount - i.PaidAmount));

        return new RevenueReportDto(
            isYearly ? "yearly" : "monthly",
            from,
            to,
            totalBilled,
            totalCollected,
            totalOutstanding,
            periods,
            byMethod);
    }

    public async Task<IReadOnlyList<DoctorPerformanceItemDto>> GetDoctorPerformanceAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default)
    {
        var from = fromUtc ?? new DateTime(_clock.UtcNow.Year, _clock.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = toUtc ?? _clock.UtcNow;

        var doctorQuery = _db.Doctors.AsNoTracking().AsQueryable();
        if (_currentUser.IsInRole(ClinicRoles.Doctor) && _currentUser.DoctorId.HasValue)
        {
            doctorQuery = doctorQuery.Where(d => d.Id == _currentUser.DoctorId.Value);
        }

        var doctors = await doctorQuery
            .OrderBy(d => d.FullName)
            .Select(d => new { d.Id, d.FullName, d.Specialization })
            .ToListAsync(cancellationToken);

        var appointments = await _db.Appointments.AsNoTracking()
            .Where(a => a.StartTimeUtc >= from && a.StartTimeUtc <= to)
            .Select(a => new { a.DoctorId, a.Status })
            .ToListAsync(cancellationToken);

        var completedItems = await _db.TreatmentItems.AsNoTracking()
            .Include(ti => ti.TreatmentPlan)
            .Where(ti => ti.Status == TreatmentItemStatus.Completed && ti.CompletedAtUtc >= from && ti.CompletedAtUtc <= to)
            .Select(ti => new { ti.TreatmentPlan.DoctorId, ti.UnitPriceSnapshot, ti.Quantity, ti.DiscountAmount })
            .ToListAsync(cancellationToken);

        return doctors.Select(doc =>
        {
            var docApts = appointments.Where(a => a.DoctorId == doc.Id).ToList();
            var docItems = completedItems.Where(i => i.DoctorId == doc.Id).ToList();
            var value = docItems.Sum(i => Math.Max(0m, decimal.Round(i.UnitPriceSnapshot * i.Quantity - i.DiscountAmount, 2, MidpointRounding.AwayFromZero)));

            return new DoctorPerformanceItemDto(
                doc.Id,
                doc.FullName,
                doc.Specialization,
                docApts.Count,
                docApts.Count(a => a.Status == AppointmentStatus.Completed),
                docApts.Count(a => a.Status == AppointmentStatus.Cancelled),
                docApts.Count(a => a.Status == AppointmentStatus.NoShow),
                docItems.Count,
                value);
        }).ToList();
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(PaginationParams pagination, string? entityName, string? action, CancellationToken cancellationToken = default)
    {
        var query = _db.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(entityName))
        {
            query = query.Where(a => a.EntityName == entityName.Trim());
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            query = query.Where(a => a.Action == action.Trim());
        }

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim();
            query = query.Where(a =>
                (a.UserEmail != null && a.UserEmail.Contains(term)) ||
                a.Action.Contains(term) ||
                a.EntityName.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.OccurredAtUtc)
            .Skip((pagination.NormalizedPageNumber - 1) * pagination.NormalizedPageSize)
            .Take(pagination.NormalizedPageSize)
            .Select(a => new AuditLogDto(
                a.Id, a.UserId, a.UserEmail, a.Action, a.EntityName,
                a.EntityId, a.OldValuesJson, a.NewValuesJson, a.IpAddress, a.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLogDto>(items, pagination.NormalizedPageNumber, pagination.NormalizedPageSize, totalCount);
    }
}
