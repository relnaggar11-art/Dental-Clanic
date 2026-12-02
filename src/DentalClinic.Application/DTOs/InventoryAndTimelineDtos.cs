using DentalClinic.Domain.Entities;

namespace DentalClinic.Application.DTOs;

public sealed record CreateInventoryItemRequestDto(
    string Sku,
    string Name,
    string Category,
    string Unit,
    int InitialQuantity,
    int ReorderLevel,
    decimal UnitCost);

public sealed record AdjustInventoryStockRequestDto(
    InventoryTransactionType TransactionType,
    int QuantityDelta,
    string? Notes);

public sealed record InventoryTransactionDto(
    Guid Id,
    Guid InventoryItemId,
    InventoryTransactionType TransactionType,
    int QuantityChange,
    int BalanceAfter,
    string? Notes,
    DateTime OccurredAtUtc);

public sealed record InventoryItemDto(
    Guid Id,
    string Sku,
    string Name,
    string Category,
    string Unit,
    int QuantityOnHand,
    int ReorderLevel,
    decimal UnitCost,
    bool IsLowStock,
    bool IsActive);

public sealed record PatientTimelineEventDto(
    string EventType,
    string Title,
    string Summary,
    DateTime OccurredAtUtc,
    Guid ReferenceId,
    string? Status);
