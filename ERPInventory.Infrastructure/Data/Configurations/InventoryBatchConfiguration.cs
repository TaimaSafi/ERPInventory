using ERPInventory.Domain.Models.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERPInventory.Infrastructure.Data.Configurations;

public sealed class InventoryBatchConfiguration : IEntityTypeConfiguration<InventoryBatchModel>
{
    public void Configure(EntityTypeBuilder<InventoryBatchModel> builder)
    {
        builder.Property(x => x.BatchNumber).HasMaxLength(100).IsRequired();
        builder.Property(x => x.OriginalQuantity).HasPrecision(18, 4);
        builder.Property(x => x.RemainingQuantity).HasPrecision(18, 4);
        builder.Property(x => x.UnitCost).HasPrecision(18, 4);

        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => x.BatchNumber).IsUnique();
        builder.HasIndex(x => new { x.WarehouseId, x.ProductId, x.ReceivedAt });
        builder.HasIndex(x => new { x.SupplierId, x.ProductId, x.ReceivedAt });

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_InventoryBatch_OriginalQuantity", "[OriginalQuantity] > 0");
            t.HasCheckConstraint("CK_InventoryBatch_RemainingQuantity", "[RemainingQuantity] >= 0 AND [RemainingQuantity] <= [OriginalQuantity]");
        });

        builder.HasOne(x => x.Warehouse).WithMany(x => x.InventoryBatches)
            .HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Product).WithMany(x => x.InventoryBatches)
            .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Supplier).WithMany(x => x.InventoryBatches)
            .HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
    }
}
