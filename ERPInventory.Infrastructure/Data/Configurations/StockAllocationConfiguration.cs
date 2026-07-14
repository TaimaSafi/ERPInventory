using ERPInventory.Domain.Models.Sale;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERPInventory.Infrastructure.Data.Configurations;

public sealed class StockAllocationConfiguration : IEntityTypeConfiguration<StockAllocationModel>
{
    public void Configure(EntityTypeBuilder<StockAllocationModel> builder)
    {
        builder.Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Property(x => x.UnitCost).HasPrecision(18, 4);

        builder.ToTable(t => t.HasCheckConstraint("CK_StockAllocation_Quantity", "[Quantity] > 0"));

        builder.HasIndex(x => new { x.SaleLineId, x.InventoryBatchId }).IsUnique();
        builder.HasIndex(x => x.InventoryBatchId);

        builder.HasOne(x => x.SaleLine).WithMany(x => x.Allocations)
            .HasForeignKey(x => x.SaleLineId).OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.InventoryBatch).WithMany(x => x.SaleAllocations)
            .HasForeignKey(x => x.InventoryBatchId).OnDelete(DeleteBehavior.Restrict);
    }
}
