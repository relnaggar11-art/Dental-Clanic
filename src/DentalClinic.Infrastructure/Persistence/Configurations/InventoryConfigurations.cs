using DentalClinic.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DentalClinic.Infrastructure.Persistence.Configurations;

internal sealed class InventoryConfigurations :
    IEntityTypeConfiguration<InventoryItem>,
    IEntityTypeConfiguration<InventoryTransaction>
{
    public void Configure(EntityTypeBuilder<InventoryItem> builder)
    {
        builder.ToTable("InventoryItems", t =>
        {
            t.HasCheckConstraint("CK_InventoryItems_Qty", "[QuantityOnHand] >= 0");
            t.HasCheckConstraint("CK_InventoryItems_Reorder", "[ReorderLevel] >= 0");
            t.HasCheckConstraint("CK_InventoryItems_Cost", "[UnitCost] >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Sku).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Unit).HasMaxLength(30).IsRequired();
        builder.Property(x => x.UnitCost).HasPrecision(18, 2);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => x.Sku).IsUnique();
        builder.HasIndex(x => new { x.IsActive, x.QuantityOnHand, x.ReorderLevel });
    }

    public void Configure(EntityTypeBuilder<InventoryTransaction> builder)
    {
        builder.ToTable("InventoryTransactions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Notes).HasMaxLength(300);
        builder.HasIndex(x => new { x.InventoryItemId, x.OccurredAtUtc });
        builder.HasOne(x => x.InventoryItem)
            .WithMany(i => i.Transactions)
            .HasForeignKey(x => x.InventoryItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
