using ERPInventory.Domain.Models.Sale;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERPInventory.Infrastructure.Data.Configurations;

public sealed class SaleConfiguration : IEntityTypeConfiguration<SaleModel>
{
    public void Configure(EntityTypeBuilder<SaleModel> builder)
    {
        builder.Property(x => x.Reference).HasMaxLength(100).IsRequired();

        builder.HasIndex(x => x.Reference).IsUnique().HasFilter("[IsValid] = 1");
        builder.HasIndex(x => new { x.WarehouseId, x.SoldAt });

        builder.HasOne(x => x.Warehouse).WithMany(x => x.Sales)
            .HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
    }
}
