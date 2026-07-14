using ERPInventory.Domain.Models.Sale;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERPInventory.Infrastructure.Data.Configurations;

public sealed class SaleLineConfiguration : IEntityTypeConfiguration<SaleLineModel>
{
    public void Configure(EntityTypeBuilder<SaleLineModel> builder)
    {
        builder.Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 4);

        builder.ToTable(t => t.HasCheckConstraint("CK_SaleLine_Quantity", "[Quantity] > 0"));

        builder.HasIndex(x => new { x.SaleId, x.ProductId });

        builder.HasOne(x => x.Sale).WithMany(x => x.Lines)
            .HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Product).WithMany(x => x.SaleLines)
            .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
