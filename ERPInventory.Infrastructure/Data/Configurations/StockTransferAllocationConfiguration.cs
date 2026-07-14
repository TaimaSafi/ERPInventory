using ERPInventory.Domain.Models.Stock;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERPInventory.Infrastructure.Data.Configurations;

public sealed class StockTransferAllocationConfiguration : IEntityTypeConfiguration<StockTransferAllocationModel>
{
    public void Configure(EntityTypeBuilder<StockTransferAllocationModel> builder)
    {
        builder.Property(x => x.Quantity).HasPrecision(18, 4);

        builder.ToTable(t => t.HasCheckConstraint("CK_StockTransferAllocation_Quantity", "[Quantity] > 0"));

        builder.HasIndex(x => new { x.StockTransferLineId, x.SourceInventoryBatchId }).IsUnique();
        builder.HasIndex(x => x.DestinationInventoryBatchId);

        builder.HasOne(x => x.StockTransferLine).WithMany(x => x.Allocations)
            .HasForeignKey(x => x.StockTransferLineId).OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.SourceInventoryBatch).WithMany(x => x.OutgoingTransferAllocations)
            .HasForeignKey(x => x.SourceInventoryBatchId).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.DestinationInventoryBatch).WithMany(x => x.IncomingTransferAllocations)
            .HasForeignKey(x => x.DestinationInventoryBatchId).OnDelete(DeleteBehavior.Restrict);
    }
}
