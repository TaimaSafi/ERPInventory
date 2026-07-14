using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Purchase;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERPInventory.Infrastructure.Data.Configurations;

public sealed class PurchaseLineConfiguration : IEntityTypeConfiguration<PurchaseLineModel>
{
    public void Configure(EntityTypeBuilder<PurchaseLineModel> builder)
    {
        builder.Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Property(x => x.UnitCost).HasPrecision(18, 4);

        builder.ToTable(t => t.HasCheckConstraint("CK_PurchaseLine_Quantity", "[Quantity] > 0"));

        builder.HasIndex(x => new { x.PurchaseId, x.ProductId });

        builder.HasOne(x => x.Purchase).WithMany(x => x.Lines)
            .HasForeignKey(x => x.PurchaseId).OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Product).WithMany(x => x.PurchaseLines)
            .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.InventoryBatch).WithOne(x => x.PurchaseLine)
            .HasForeignKey<InventoryBatchModel>(x => x.PurchaseLineId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
