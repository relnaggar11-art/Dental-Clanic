using DentalClinic.Domain.Common;

namespace DentalClinic.Domain.Entities;

public enum InventoryTransactionType : byte
{
    StockIn = 1,
    StockOut = 2,
    Adjustment = 3
}

public sealed class InventoryItem : AuditableEntity
{
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Unit { get; set; } = "Unit";
    public int QuantityOnHand { get; private set; }
    public int ReorderLevel { get; set; } = 10;
    public decimal UnitCost { get; set; }
    public bool IsActive { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];

    public ICollection<InventoryTransaction> Transactions { get; set; } = new List<InventoryTransaction>();

    public bool IsLowStock => IsActive && QuantityOnHand <= ReorderLevel;

    public InventoryTransaction ApplyStockChange(
        InventoryTransactionType type,
        int quantityDelta,
        string? notes,
        Guid? performedByUserId,
        DateTime occurredAtUtc)
    {
        if (quantityDelta == 0)
        {
            throw new BusinessRuleException("Stock change quantity cannot be zero.");
        }

        var signedDelta = type switch
        {
            InventoryTransactionType.StockIn => Math.Abs(quantityDelta),
            InventoryTransactionType.StockOut => -Math.Abs(quantityDelta),
            InventoryTransactionType.Adjustment => quantityDelta,
            _ => throw new BusinessRuleException("Invalid inventory transaction type.")
        };

        var newBalance = QuantityOnHand + signedDelta;
        if (newBalance < 0)
        {
            throw new BusinessRuleException(
                $"Insufficient stock for '{Name}'. Current quantity: {QuantityOnHand}, requested reduction: {Math.Abs(signedDelta)}.",
                "insufficient_stock");
        }

        QuantityOnHand = newBalance;

        var tx = new InventoryTransaction
        {
            InventoryItemId = Id,
            TransactionType = type,
            QuantityChange = signedDelta,
            BalanceAfter = newBalance,
            Notes = notes?.Trim(),
            PerformedByUserId = performedByUserId,
            OccurredAtUtc = occurredAtUtc
        };

        Transactions.Add(tx);
        return tx;
    }
}

public sealed class InventoryTransaction : BaseEntity
{
    public Guid InventoryItemId { get; set; }
    public InventoryTransactionType TransactionType { get; set; }
    public int QuantityChange { get; set; }
    public int BalanceAfter { get; set; }
    public string? Notes { get; set; }
    public Guid? PerformedByUserId { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;

    public InventoryItem InventoryItem { get; set; } = null!;
}
