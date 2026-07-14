using ERPInventory.Domain.Models.Purchase;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERPInventory.Infrastructure.Data.Configurations;

public sealed class PurchaseConfiguration : IEntityTypeConfiguration<PurchaseModel>
{
    public void Configure(EntityTypeBuilder<PurchaseModel> builder)
    {
        builder.Property(x => x.Reference).HasMaxLength(100).IsRequired();

        builder.HasIndex(x => x.Reference).IsUnique().HasFilter("[IsValid] = 1");
        builder.HasIndex(x => new { x.WarehouseId, x.ReceivedAt });
        builder.HasIndex(x => new { x.SupplierId, x.ReceivedAt });

        builder.HasOne(x => x.Supplier).WithMany(x => x.Purchases)
            .HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Warehouse).WithMany(x => x.Purchases)
            .HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
    }
}
