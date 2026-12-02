using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Domain.Entities;
using DentalClinic.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Application.Features;

public interface IInventoryService
{
    Task<PagedResult<InventoryItemDto>> GetAllAsync(PaginationParams pagination, string? category, bool? lowStockOnly, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InventoryItemDto>> GetLowStockAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InventoryTransactionDto>> GetTransactionsAsync(Guid itemId, CancellationToken cancellationToken = default);
    Task<InventoryItemDto> CreateAsync(CreateInventoryItemRequestDto request, CancellationToken cancellationToken = default);
    Task<InventoryItemDto> AdjustStockAsync(Guid itemId, AdjustInventoryStockRequestDto request, CancellationToken cancellationToken = default);
}

public interface IPatientTimelineService
{
    Task<IReadOnlyList<PatientTimelineEventDto>> GetTimelineAsync(Guid patientId, CancellationToken cancellationToken = default);
}

public sealed class InventoryService : IInventoryService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditService _audit;

    public InventoryService(IApplicationDbContext db, ICurrentUserService currentUser, IDateTimeProvider clock, IAuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
    }

    public async Task<PagedResult<InventoryItemDto>> GetAllAsync(PaginationParams pagination, string? category, bool? lowStockOnly, CancellationToken cancellationToken = default)
    {
        var query = _db.InventoryItems.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim();
            query = query.Where(i => i.Name.Contains(term) || i.Sku.Contains(term) || i.Category.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(i => i.Category == category.Trim());
        }

        if (lowStockOnly == true)
        {
            query = query.Where(i => i.IsActive && i.QuantityOnHand <= i.ReorderLevel);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(i => i.Name)
            .Skip((pagination.NormalizedPageNumber - 1) * pagination.NormalizedPageSize)
            .Take(pagination.NormalizedPageSize)
            .Select(i => new InventoryItemDto(
                i.Id, i.Sku, i.Name, i.Category, i.Unit,
                i.QuantityOnHand, i.ReorderLevel, i.UnitCost,
                i.IsActive && i.QuantityOnHand <= i.ReorderLevel, i.IsActive))
            .ToListAsync(cancellationToken);

        return new PagedResult<InventoryItemDto>(items, pagination.NormalizedPageNumber, pagination.NormalizedPageSize, totalCount);
    }

    public async Task<IReadOnlyList<InventoryItemDto>> GetLowStockAsync(CancellationToken cancellationToken = default) =>
        await _db.InventoryItems.AsNoTracking()
            .Where(i => i.IsActive && i.QuantityOnHand <= i.ReorderLevel)
            .OrderBy(i => i.QuantityOnHand)
            .Select(i => new InventoryItemDto(
                i.Id, i.Sku, i.Name, i.Category, i.Unit,
                i.QuantityOnHand, i.ReorderLevel, i.UnitCost, true, i.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InventoryTransactionDto>> GetTransactionsAsync(Guid itemId, CancellationToken cancellationToken = default)
    {
        if (!await _db.InventoryItems.AnyAsync(i => i.Id == itemId, cancellationToken))
        {
            throw new NotFoundException(nameof(InventoryItem), itemId);
        }

        return await _db.InventoryTransactions.AsNoTracking()
            .Where(t => t.InventoryItemId == itemId)
            .OrderByDescending(t => t.OccurredAtUtc)
            .Select(t => new InventoryTransactionDto(t.Id, t.InventoryItemId, t.TransactionType, t.QuantityChange, t.BalanceAfter, t.Notes, t.OccurredAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<InventoryItemDto> CreateAsync(CreateInventoryItemRequestDto request, CancellationToken cancellationToken = default)
    {
        var sku = request.Sku.Trim().ToUpperInvariant();
        if (await _db.InventoryItems.AnyAsync(i => i.Sku == sku, cancellationToken))
        {
            throw new ConflictException($"Inventory SKU '{sku}' already exists.");
        }

        var now = _clock.UtcNow;
        var item = new InventoryItem
        {
            Sku = sku,
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            Unit = request.Unit.Trim(),
            ReorderLevel = request.ReorderLevel,
            UnitCost = decimal.Round(request.UnitCost, 2, MidpointRounding.AwayFromZero),
            IsActive = true,
            CreatedAtUtc = now,
            CreatedByUserId = _currentUser.UserId
        };

        if (request.InitialQuantity > 0)
        {
            item.ApplyStockChange(InventoryTransactionType.StockIn, request.InitialQuantity, "Initial stock", _currentUser.UserId, now);
        }

        _db.InventoryItems.Add(item);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("InventoryItemCreated", nameof(InventoryItem), item.Id.ToString(), null, new { item.Sku, item.QuantityOnHand }, cancellationToken: cancellationToken);

        return MapDto(item);
    }

    public async Task<InventoryItemDto> AdjustStockAsync(Guid itemId, AdjustInventoryStockRequestDto request, CancellationToken cancellationToken = default)
    {
        var item = await _db.InventoryItems.FirstOrDefaultAsync(i => i.Id == itemId, cancellationToken)
            ?? throw new NotFoundException(nameof(InventoryItem), itemId);

        var tx = item.ApplyStockChange(request.TransactionType, request.QuantityDelta, request.Notes, _currentUser.UserId, _clock.UtcNow);
        item.UpdatedAtUtc = _clock.UtcNow;
        item.UpdatedByUserId = _currentUser.UserId;

        _db.InventoryTransactions.Add(tx);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("InventoryStockAdjusted", nameof(InventoryItem), item.Id.ToString(), null, new { request.TransactionType, tx.QuantityChange, tx.BalanceAfter }, cancellationToken: cancellationToken);

        return MapDto(item);
    }

    private static InventoryItemDto MapDto(InventoryItem i) => new(
        i.Id, i.Sku, i.Name, i.Category, i.Unit, i.QuantityOnHand, i.ReorderLevel, i.UnitCost, i.IsLowStock, i.IsActive);
}

public sealed class PatientTimelineService : IPatientTimelineService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public PatientTimelineService(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<PatientTimelineEventDto>> GetTimelineAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        if (!await _db.Patients.AnyAsync(p => p.Id == patientId, cancellationToken))
        {
            throw new NotFoundException(nameof(Patient), patientId);
        }

        var events = new List<PatientTimelineEventDto>();
        var isAccountant = _currentUser.IsInRole(ClinicRoles.Accountant);
        var canSeeClinical = _currentUser.IsInRole(ClinicRoles.Admin) || _currentUser.IsInRole(ClinicRoles.Doctor);
        var canSeeFinancial = _currentUser.IsInRole(ClinicRoles.Admin) || _currentUser.IsInRole(ClinicRoles.Accountant) || _currentUser.IsInRole(ClinicRoles.Receptionist);

        if (!isAccountant)
        {
            var apts = await _db.Appointments.AsNoTracking()
                .Include(a => a.Doctor)
                .Where(a => a.PatientId == patientId)
                .Select(a => new PatientTimelineEventDto(
                    "Appointment",
                    $"Appointment with {a.Doctor.FullName}",
                    $"{a.DurationMinutes} min" + (a.Reason != null ? $" — {a.Reason}" : ""),
                    a.StartTimeUtc,
                    a.Id,
                    a.Status.ToString()))
                .ToListAsync(cancellationToken);
            events.AddRange(apts);
        }

        if (canSeeClinical)
        {
            var records = await _db.MedicalRecords.AsNoTracking()
                .Include(m => m.Doctor)
                .Where(m => m.PatientId == patientId)
                .Select(m => new PatientTimelineEventDto(
                    "MedicalRecord",
                    $"Clinical Visit ({m.Doctor.FullName})",
                    m.ChiefComplaint,
                    m.CreatedAtUtc,
                    m.Id,
                    m.IsFinalized ? "Finalized" : "Draft"))
                .ToListAsync(cancellationToken);
            events.AddRange(records);

            var conditions = await _db.ToothConditions.AsNoTracking()
                .Where(c => c.PatientId == patientId)
                .Select(c => new PatientTimelineEventDto(
                    "DentalChart",
                    $"Tooth #{c.FdiCode}{(c.SurfaceCode != null ? $" ({c.SurfaceCode})" : "")}",
                    $"{c.ConditionType} — {c.ConditionStatus}",
                    c.RecordedAtUtc,
                    c.Id,
                    c.ConditionStatus.ToString()))
                .ToListAsync(cancellationToken);
            events.AddRange(conditions);

            var prescriptions = await _db.Prescriptions.AsNoTracking()
                .Include(p => p.Doctor)
                .Include(p => p.Items)
                .Where(p => p.PatientId == patientId)
                .Select(p => new PatientTimelineEventDto(
                    "Prescription",
                    $"Prescription by {p.Doctor.FullName}",
                    $"{p.Items.Count} medication(s) prescribed",
                    p.IssuedAtUtc,
                    p.Id,
                    "Issued"))
                .ToListAsync(cancellationToken);
            events.AddRange(prescriptions);
        }

        if (canSeeFinancial)
        {
            var invoices = await _db.Invoices.AsNoTracking()
                .Where(i => i.PatientId == patientId)
                .Select(i => new PatientTimelineEventDto(
                    "Invoice",
                    $"Invoice {i.InvoiceNumber}",
                    $"Total: {i.TotalAmount:F2} | Paid: {i.PaidAmount:F2}",
                    i.IssuedAtUtc ?? i.CreatedAtUtc,
                    i.Id,
                    i.Status.ToString()))
                .ToListAsync(cancellationToken);
            events.AddRange(invoices);

            var payments = await _db.Payments.AsNoTracking()
                .Include(p => p.Invoice)
                .Where(p => p.Invoice.PatientId == patientId)
                .Select(p => new PatientTimelineEventDto(
                    "Payment",
                    $"Payment ({p.PaymentMethod})",
                    $"Amount: {p.Amount:F2} for {p.Invoice.InvoiceNumber}",
                    p.PaidAtUtc,
                    p.Id,
                    "Posted"))
                .ToListAsync(cancellationToken);
            events.AddRange(payments);
        }

        return events.OrderByDescending(e => e.OccurredAtUtc).ToList();
    }
}
