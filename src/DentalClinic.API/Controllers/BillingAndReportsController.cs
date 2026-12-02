using DentalClinic.Application.Common;
using DentalClinic.Application.DTOs;
using DentalClinic.Application.Features;
using DentalClinic.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DentalClinic.API.Controllers;

[ApiController]
[Authorize]
public sealed class BillingController : ControllerBase
{
    private readonly IBillingService _billingService;

    public BillingController(IBillingService billingService) => _billingService = billingService;

    [HttpGet("api/invoices")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Accountant}")]
    public async Task<ActionResult<PagedResult<InvoiceDto>>> GetInvoices(
        [FromQuery] PaginationParams pagination,
        [FromQuery] Guid? patientId,
        [FromQuery] InvoiceStatus? status,
        [FromQuery] bool? hasOutstandingBalance,
        CancellationToken ct) =>
        Ok(await _billingService.GetInvoicesAsync(pagination, patientId, status, hasOutstandingBalance, ct));

    [HttpGet("api/invoices/{id:guid}")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Accountant},{ClinicRoles.Receptionist}")]
    public async Task<ActionResult<InvoiceDto>> GetInvoiceById(Guid id, CancellationToken ct) =>
        Ok(await _billingService.GetInvoiceByIdAsync(id, ct));

    [HttpGet("api/invoices/{id:guid}/print")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Accountant},{ClinicRoles.Receptionist}")]
    public async Task<ActionResult<PrintableInvoiceDto>> PrintInvoice(Guid id, CancellationToken ct) =>
        Ok(await _billingService.GetPrintableInvoiceAsync(id, ct));

    [HttpPost("api/invoices")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Accountant}")]
    public async Task<ActionResult<InvoiceDto>> CreateInvoice([FromBody] CreateInvoiceRequestDto request, CancellationToken ct)
    {
        var created = await _billingService.CreateInvoiceAsync(request, ct);
        return CreatedAtAction(nameof(GetInvoiceById), new { id = created.Id }, created);
    }

    [HttpPost("api/invoices/{id:guid}/issue")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Accountant}")]
    public async Task<ActionResult<InvoiceDto>> IssueInvoice(Guid id, CancellationToken ct) =>
        Ok(await _billingService.IssueInvoiceAsync(id, ct));

    [HttpPost("api/invoices/{id:guid}/void")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Accountant}")]
    public async Task<ActionResult<InvoiceDto>> VoidInvoice(Guid id, [FromBody] VoidInvoiceRequestDto request, CancellationToken ct) =>
        Ok(await _billingService.VoidInvoiceAsync(id, request, ct));

    [HttpGet("api/payments")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Accountant}")]
    public async Task<ActionResult<PagedResult<PaymentDto>>> GetPayments(
        [FromQuery] PaginationParams pagination,
        [FromQuery] Guid? invoiceId,
        [FromQuery] Guid? patientId,
        [FromQuery] PaymentMethod? paymentMethod,
        CancellationToken ct) =>
        Ok(await _billingService.GetPaymentsAsync(pagination, invoiceId, patientId, paymentMethod, ct));

    [HttpPost("api/payments")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Accountant}")]
    public async Task<ActionResult<PaymentDto>> RecordPayment([FromBody] CreatePaymentRequestDto request, CancellationToken ct)
    {
        var created = await _billingService.RecordPaymentAsync(request, ct);
        return CreatedAtAction(nameof(GetPayments), new { invoiceId = created.InvoiceId }, created);
    }
}

[ApiController]
[Authorize]
public sealed class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService) => _reportService = reportService;

    [HttpGet("api/reports/dashboard")]
    public async Task<ActionResult<DashboardReportDto>> GetDashboard(CancellationToken ct) =>
        Ok(await _reportService.GetDashboardAsync(ct));

    [HttpGet("api/reports/revenue")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Accountant}")]
    public async Task<ActionResult<RevenueReportDto>> GetRevenue(
        [FromQuery] string granularity = "monthly",
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        CancellationToken ct = default) =>
        Ok(await _reportService.GetRevenueReportAsync(granularity, fromUtc, toUtc, ct));

    [HttpGet("api/reports/doctors")]
    [Authorize(Roles = $"{ClinicRoles.Admin},{ClinicRoles.Doctor}")]
    public async Task<ActionResult<IReadOnlyList<DoctorPerformanceItemDto>>> GetDoctorPerformance(
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        CancellationToken ct = default) =>
        Ok(await _reportService.GetDoctorPerformanceAsync(fromUtc, toUtc, ct));

    [HttpGet("api/audit-logs")]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> GetAuditLogs(
        [FromQuery] PaginationParams pagination,
        [FromQuery] string? entityName,
        [FromQuery] string? action,
        CancellationToken ct) =>
        Ok(await _reportService.GetAuditLogsAsync(pagination, entityName, action, ct));
}
