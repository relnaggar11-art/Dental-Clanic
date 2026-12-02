using DentalClinic.Domain.Enums;

namespace DentalClinic.Application.DTOs;

public sealed record CreateInvoiceItemRequestDto(
    Guid? TreatmentItemId,
    Guid? ProcedureId,
    int Quantity,
    decimal DiscountAmount,
    string? Description);

public sealed record CreateInvoiceRequestDto(
    Guid PatientId,
    Guid? TreatmentPlanId,
    decimal InvoiceDiscountAmount,
    DateOnly? DueDate,
    string? Notes,
    bool IssueImmediately,
    IReadOnlyList<CreateInvoiceItemRequestDto> Items);

public sealed record VoidInvoiceRequestDto(string Reason);

public sealed record InvoiceItemDto(
    Guid Id,
    Guid? TreatmentItemId,
    Guid ProcedureId,
    string Description,
    int? FdiCode,
    int Quantity,
    decimal UnitPrice,
    decimal DiscountAmount,
    decimal LineTotal);

public sealed record PaymentDto(
    Guid Id,
    Guid InvoiceId,
    string InvoiceNumber,
    Guid PatientId,
    string PatientName,
    decimal Amount,
    PaymentMethod PaymentMethod,
    string? ReferenceNumber,
    string? Notes,
    DateTime PaidAtUtc,
    Guid RecordedByUserId);

public sealed record InvoiceDto(
    Guid Id,
    string InvoiceNumber,
    Guid PatientId,
    string PatientName,
    Guid? TreatmentPlanId,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal OutstandingBalance,
    InvoiceStatus Status,
    DateTime? IssuedAtUtc,
    DateOnly? DueDate,
    string? VoidReason,
    string? Notes,
    DateTime CreatedAtUtc,
    byte[] RowVersion,
    IReadOnlyList<InvoiceItemDto> Items,
    IReadOnlyList<PaymentDto> Payments);

public sealed record PrintableInvoiceDto(
    string ClinicName,
    string? ClinicPhone,
    string? ClinicAddress,
    string CurrencyCode,
    string InvoiceNumber,
    DateTime? IssuedAtUtc,
    DateOnly? DueDate,
    InvoiceStatus Status,
    string PatientCode,
    string PatientName,
    string PatientPhone,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal OutstandingBalance,
    IReadOnlyList<InvoiceItemDto> Items,
    IReadOnlyList<PaymentDto> Payments);

public sealed record CreatePaymentRequestDto(
    Guid InvoiceId,
    decimal Amount,
    PaymentMethod PaymentMethod,
    string? ReferenceNumber,
    string? Notes);

public sealed record DashboardReportDto(
    int TotalPatients,
    int NewPatientsThisMonth,
    int TodayAppointmentsTotal,
    int TodayScheduledOrConfirmed,
    int TodayCheckedIn,
    int TodayCompleted,
    int TodayCancelledOrNoShow,
    decimal? TotalBilledThisMonth,
    decimal? TotalCollectedThisMonth,
    decimal? TotalOutstandingReceivables);

public sealed record RevenuePeriodItemDto(
    int Year,
    int? Month,
    string Label,
    decimal BilledAmount,
    decimal CollectedAmount,
    int InvoiceCount,
    int PaymentCount);

public sealed record PaymentMethodBreakdownDto(
    PaymentMethod PaymentMethod,
    decimal TotalAmount,
    int PaymentCount);

public sealed record RevenueReportDto(
    string Granularity,
    DateTime FromUtc,
    DateTime ToUtc,
    decimal TotalBilled,
    decimal TotalCollected,
    decimal TotalOutstanding,
    IReadOnlyList<RevenuePeriodItemDto> Periods,
    IReadOnlyList<PaymentMethodBreakdownDto> ByPaymentMethod);

public sealed record DoctorPerformanceItemDto(
    Guid DoctorId,
    string DoctorName,
    string Specialization,
    int TotalAppointments,
    int CompletedAppointments,
    int CancelledAppointments,
    int NoShowAppointments,
    int CompletedProcedures,
    decimal BilledTreatmentValue);

public sealed record AuditLogDto(
    Guid Id,
    Guid? UserId,
    string? UserEmail,
    string Action,
    string EntityName,
    string? EntityId,
    string? OldValuesJson,
    string? NewValuesJson,
    string? IpAddress,
    DateTime OccurredAtUtc);
