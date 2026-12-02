using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Domain.Entities;
using DentalClinic.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Application.Features;

public interface IBillingService
{
    Task<PagedResult<InvoiceDto>> GetInvoicesAsync(PaginationParams pagination, Guid? patientId, InvoiceStatus? status, bool? hasOutstandingBalance, CancellationToken cancellationToken = default);
    Task<InvoiceDto> GetInvoiceByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PrintableInvoiceDto> GetPrintableInvoiceAsync(Guid id, CancellationToken cancellationToken = default);
    Task<InvoiceDto> CreateInvoiceAsync(CreateInvoiceRequestDto request, CancellationToken cancellationToken = default);
    Task<InvoiceDto> IssueInvoiceAsync(Guid id, CancellationToken cancellationToken = default);
    Task<InvoiceDto> VoidInvoiceAsync(Guid id, VoidInvoiceRequestDto request, CancellationToken cancellationToken = default);
    Task<PagedResult<PaymentDto>> GetPaymentsAsync(PaginationParams pagination, Guid? invoiceId, Guid? patientId, PaymentMethod? method, CancellationToken cancellationToken = default);
    Task<PaymentDto> RecordPaymentAsync(CreatePaymentRequestDto request, CancellationToken cancellationToken = default);
}

public sealed class BillingService : IBillingService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditService _audit;

    public BillingService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock,
        IAuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
    }

    public async Task<PagedResult<InvoiceDto>> GetInvoicesAsync(PaginationParams pagination, Guid? patientId, InvoiceStatus? status, bool? hasOutstandingBalance, CancellationToken cancellationToken = default)
    {
        var query = _db.Invoices.AsNoTracking()
            .Include(i => i.Patient)
            .Include(i => i.Items)
            .Include(i => i.Payments)
            .AsQueryable();

        if (patientId.HasValue) query = query.Where(i => i.PatientId == patientId.Value);
        if (status.HasValue) query = query.Where(i => i.Status == status.Value);
        if (hasOutstandingBalance == true)
        {
            query = query.Where(i => (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid) && i.TotalAmount > i.PaidAmount);
        }

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim();
            query = query.Where(i => i.InvoiceNumber.Contains(term) || i.Patient.FullName.Contains(term) || i.Patient.PatientCode.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var invoices = await query
            .OrderByDescending(i => i.CreatedAtUtc)
            .Skip((pagination.NormalizedPageNumber - 1) * pagination.NormalizedPageSize)
            .Take(pagination.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<InvoiceDto>(invoices.Select(MapInvoiceDto).ToList(), pagination.NormalizedPageNumber, pagination.NormalizedPageSize, totalCount);
    }

    public async Task<InvoiceDto> GetInvoiceByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var invoice = await _db.Invoices.AsNoTracking()
            .Include(i => i.Patient)
            .Include(i => i.Items)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), id);

        return MapInvoiceDto(invoice);
    }

    public async Task<PrintableInvoiceDto> GetPrintableInvoiceAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var invoice = await _db.Invoices.AsNoTracking()
            .Include(i => i.Patient)
            .Include(i => i.Items)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), id);

        var settings = await _db.ClinicSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);

        return new PrintableInvoiceDto(
            settings?.ClinicName ?? "DCMS Dental Clinic",
            settings?.Phone,
            settings?.Address,
            settings?.CurrencyCode ?? "EGP",
            invoice.InvoiceNumber,
            invoice.IssuedAtUtc,
            invoice.DueDate,
            invoice.Status,
            invoice.Patient.PatientCode,
            invoice.Patient.FullName,
            invoice.Patient.Phone,
            invoice.Subtotal,
            invoice.DiscountAmount,
            invoice.TaxAmount,
            invoice.TotalAmount,
            invoice.PaidAmount,
            invoice.OutstandingBalance,
            invoice.Items.Select(MapItemDto).ToList(),
            invoice.Payments.OrderBy(p => p.PaidAtUtc).Select(p => MapPaymentDto(p, invoice)).ToList());
    }

    public async Task<InvoiceDto> CreateInvoiceAsync(CreateInvoiceRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.Items.Count == 0)
        {
            throw new BusinessRuleException("An invoice must contain at least one line item.");
        }

        var invoiceId = await _db.ExecuteInTransactionAsync(async ct =>
        {
            var patientExists = await _db.Patients.AnyAsync(p => p.Id == request.PatientId, ct);
            if (!patientExists)
            {
                throw new NotFoundException(nameof(Patient), request.PatientId);
            }

            if (request.TreatmentPlanId.HasValue)
            {
                var planMatches = await _db.TreatmentPlans.AnyAsync(
                    tp => tp.Id == request.TreatmentPlanId.Value && tp.PatientId == request.PatientId, ct);
                if (!planMatches)
                {
                    throw new BusinessRuleException("Treatment plan does not belong to the specified patient.");
                }
            }

            var taxRate = await _db.ClinicSettings.AsNoTracking()
                .Select(s => s.TaxRatePercent)
                .FirstOrDefaultAsync(ct);

            var count = await _db.Invoices.CountAsync(ct);
            var now = _clock.UtcNow;

            var invoice = new Invoice
            {
                InvoiceNumber = $"INV-{now:yyyyMM}-{(count + 1):D5}",
                PatientId = request.PatientId,
                TreatmentPlanId = request.TreatmentPlanId,
                DueDate = request.DueDate,
                Notes = request.Notes?.Trim(),
                CreatedAtUtc = now,
                CreatedByUserId = _currentUser.UserId
            };

            foreach (var itemReq in request.Items)
            {
                if (itemReq.TreatmentItemId.HasValue)
                {
                    var ti = await _db.TreatmentItems
                        .Include(x => x.TreatmentPlan)
                        .Include(x => x.Procedure)
                        .Include(x => x.InvoiceItem)
                        .FirstOrDefaultAsync(x => x.Id == itemReq.TreatmentItemId.Value, ct)
                        ?? throw new NotFoundException(nameof(TreatmentItem), itemReq.TreatmentItemId.Value);

                    if (ti.TreatmentPlan.PatientId != request.PatientId)
                    {
                        throw new BusinessRuleException("Treatment item does not belong to this patient.");
                    }

                    if (ti.Status == TreatmentItemStatus.Cancelled)
                    {
                        throw new BusinessRuleException("Cancelled treatment items cannot be billed.");
                    }

                    if (ti.InvoiceItem is not null)
                    {
                        throw new ConflictException($"Treatment item '{ti.Id}' has already been billed.");
                    }

                    var qty = itemReq.Quantity > 0 ? itemReq.Quantity : ti.Quantity;
                    var disc = itemReq.DiscountAmount >= 0m ? decimal.Round(itemReq.DiscountAmount, 2, MidpointRounding.AwayFromZero) : ti.DiscountAmount;
                    var lineTotal = Math.Max(0m, decimal.Round(ti.UnitPriceSnapshot * qty - disc, 2, MidpointRounding.AwayFromZero));

                    invoice.Items.Add(new InvoiceItem
                    {
                        TreatmentItemId = ti.Id,
                        ProcedureId = ti.ProcedureId,
                        Description = string.IsNullOrWhiteSpace(itemReq.Description) ? ti.Procedure.Name : itemReq.Description.Trim(),
                        FdiCode = ti.FdiCode,
                        Quantity = qty,
                        UnitPrice = ti.UnitPriceSnapshot,
                        DiscountAmount = disc,
                        LineTotal = lineTotal
                    });
                }
                else if (itemReq.ProcedureId.HasValue)
                {
                    var proc = await _db.Procedures.AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Id == itemReq.ProcedureId.Value, ct)
                        ?? throw new NotFoundException(nameof(Procedure), itemReq.ProcedureId.Value);

                    var qty = Math.Max(1, itemReq.Quantity);
                    var disc = Math.Max(0m, decimal.Round(itemReq.DiscountAmount, 2, MidpointRounding.AwayFromZero));
                    var lineTotal = Math.Max(0m, decimal.Round(proc.DefaultPrice * qty - disc, 2, MidpointRounding.AwayFromZero));

                    invoice.Items.Add(new InvoiceItem
                    {
                        ProcedureId = proc.Id,
                        Description = string.IsNullOrWhiteSpace(itemReq.Description) ? proc.Name : itemReq.Description.Trim(),
                        Quantity = qty,
                        UnitPrice = proc.DefaultPrice,
                        DiscountAmount = disc,
                        LineTotal = lineTotal
                    });
                }
                else
                {
                    throw new BusinessRuleException("Each invoice item must specify either TreatmentItemId or ProcedureId.");
                }
            }

            invoice.RecalculateTotals(request.InvoiceDiscountAmount, taxRate);
            if (request.IssueImmediately)
            {
                invoice.Issue(now);
            }

            _db.Invoices.Add(invoice);
            await _db.SaveChangesAsync(ct);
            return invoice.Id;
        }, "billing:invoice-create", cancellationToken);

        await _audit.LogAsync("InvoiceCreated", nameof(Invoice), invoiceId.ToString(), null, new { request.PatientId, request.IssueImmediately }, cancellationToken: cancellationToken);
        return await GetInvoiceByIdAsync(invoiceId, cancellationToken);
    }

    public async Task<InvoiceDto> IssueInvoiceAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var invoice = await _db.Invoices
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), id);

        invoice.Issue(_clock.UtcNow);
        invoice.UpdatedAtUtc = _clock.UtcNow;
        invoice.UpdatedByUserId = _currentUser.UserId;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("InvoiceIssued", nameof(Invoice), invoice.Id.ToString(), null, new { invoice.InvoiceNumber, invoice.TotalAmount }, cancellationToken: cancellationToken);

        return await GetInvoiceByIdAsync(invoice.Id, cancellationToken);
    }

    public async Task<InvoiceDto> VoidInvoiceAsync(Guid id, VoidInvoiceRequestDto request, CancellationToken cancellationToken = default)
    {
        var invoice = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), id);

        invoice.Void(request.Reason);
        invoice.UpdatedAtUtc = _clock.UtcNow;
        invoice.UpdatedByUserId = _currentUser.UserId;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogAsync("InvoiceVoided", nameof(Invoice), invoice.Id.ToString(), null, new { invoice.VoidReason }, cancellationToken: cancellationToken);

        return await GetInvoiceByIdAsync(invoice.Id, cancellationToken);
    }

    public async Task<PagedResult<PaymentDto>> GetPaymentsAsync(PaginationParams pagination, Guid? invoiceId, Guid? patientId, PaymentMethod? method, CancellationToken cancellationToken = default)
    {
        var query = _db.Payments.AsNoTracking()
            .Include(p => p.Invoice).ThenInclude(i => i.Patient)
            .AsQueryable();

        if (invoiceId.HasValue) query = query.Where(p => p.InvoiceId == invoiceId.Value);
        if (patientId.HasValue) query = query.Where(p => p.Invoice.PatientId == patientId.Value);
        if (method.HasValue) query = query.Where(p => p.PaymentMethod == method.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var payments = await query
            .OrderByDescending(p => p.PaidAtUtc)
            .Skip((pagination.NormalizedPageNumber - 1) * pagination.NormalizedPageSize)
            .Take(pagination.NormalizedPageSize)
            .Select(p => new PaymentDto(
                p.Id, p.InvoiceId, p.Invoice.InvoiceNumber, p.Invoice.PatientId, p.Invoice.Patient.FullName,
                p.Amount, p.PaymentMethod, p.ReferenceNumber, p.Notes, p.PaidAtUtc, p.RecordedByUserId))
            .ToListAsync(cancellationToken);

        return new PagedResult<PaymentDto>(payments, pagination.NormalizedPageNumber, pagination.NormalizedPageSize, totalCount);
    }

    public async Task<PaymentDto> RecordPaymentAsync(CreatePaymentRequestDto request, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId ?? Guid.Empty;
        var lockKey = $"inv:{request.InvoiceId}";

        var result = await _db.ExecuteInTransactionAsync(async ct =>
        {
            var invoice = await _db.Invoices
                .Include(i => i.Patient)
                .Include(i => i.Payments)
                .FirstOrDefaultAsync(i => i.Id == request.InvoiceId, ct)
                ?? throw new NotFoundException(nameof(Invoice), request.InvoiceId);

            var payment = invoice.RecordPayment(
                request.Amount,
                request.PaymentMethod,
                userId,
                _clock.UtcNow,
                request.ReferenceNumber,
                request.Notes);

            invoice.UpdatedAtUtc = _clock.UtcNow;
            invoice.UpdatedByUserId = userId;

            _db.Payments.Add(payment);
            await _db.SaveChangesAsync(ct);

            return MapPaymentDto(payment, invoice);
        }, lockKey, cancellationToken);

        await _audit.LogAsync("PaymentRecorded", nameof(Payment), result.Id.ToString(), null, new { result.InvoiceId, result.Amount, result.PaymentMethod }, cancellationToken: cancellationToken);
        return result;
    }

    private static InvoiceItemDto MapItemDto(InvoiceItem i) => new(
        i.Id, i.TreatmentItemId, i.ProcedureId, i.Description, i.FdiCode, i.Quantity, i.UnitPrice, i.DiscountAmount, i.LineTotal);

    private static PaymentDto MapPaymentDto(Payment p, Invoice inv) => new(
        p.Id, p.InvoiceId, inv.InvoiceNumber, inv.PatientId, inv.Patient.FullName,
        p.Amount, p.PaymentMethod, p.ReferenceNumber, p.Notes, p.PaidAtUtc, p.RecordedByUserId);

    private static InvoiceDto MapInvoiceDto(Invoice inv) => new(
        inv.Id, inv.InvoiceNumber, inv.PatientId, inv.Patient.FullName, inv.TreatmentPlanId,
        inv.Subtotal, inv.DiscountAmount, inv.TaxAmount, inv.TotalAmount, inv.PaidAmount, inv.OutstandingBalance,
        inv.Status, inv.IssuedAtUtc, inv.DueDate, inv.VoidReason, inv.Notes, inv.CreatedAtUtc, inv.RowVersion,
        inv.Items.Select(MapItemDto).ToList(),
        inv.Payments.OrderBy(p => p.PaidAtUtc).Select(p => MapPaymentDto(p, inv)).ToList());
}
