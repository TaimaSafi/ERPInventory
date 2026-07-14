using ERPInventory.Domain.Models.Stock;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERPInventory.Infrastructure.Data.Configurations;

public sealed class StockTransferLineConfiguration : IEntityTypeConfiguration<StockTransferLineModel>
{
    public void Configure(EntityTypeBuilder<StockTransferLineModel> builder)
    {
        builder.Property(x => x.Quantity).HasPrecision(18, 4);

        builder.ToTable(t => t.HasCheckConstraint("CK_StockTransferLine_Quantity", "[Quantity] > 0"));

        builder.HasIndex(x => new { x.StockTransferId, x.ProductId }).IsUnique();

        builder.HasOne(x => x.StockTransfer).WithMany(x => x.Lines)
            .HasForeignKey(x => x.StockTransferId).OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Product).WithMany(x => x.TransferLines)
            .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
