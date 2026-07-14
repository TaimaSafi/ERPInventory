using ERPInventory.Domain.Models.Product;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERPInventory.Infrastructure.Data.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<ProductModel>
{
    public void Configure(EntityTypeBuilder<ProductModel> builder)
    {
        builder.Property(x => x.Sku).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(250).IsRequired();
        builder.Property(x => x.LowStockThreshold).HasPrecision(18, 4);

        builder.HasIndex(x => x.Sku).IsUnique().HasFilter("[IsValid] = 1");
        builder.HasIndex(x => x.ProductCategoryId);

        builder.HasOne(x => x.ProductCategory).WithMany(x => x.Products)
            .HasForeignKey(x => x.ProductCategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}
