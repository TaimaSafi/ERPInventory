using ERPInventory.Domain.Models.Stock;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERPInventory.Infrastructure.Data.Configurations;

public sealed class StockTransferConfiguration : IEntityTypeConfiguration<StockTransferModel>
{
    public void Configure(EntityTypeBuilder<StockTransferModel> builder)
    {
        builder.Property(x => x.Reference).HasMaxLength(100).IsRequired();
        builder.Property(x => x.IdempotencyKey).HasMaxLength(200).IsRequired();

        builder.HasIndex(x => x.Reference).IsUnique().HasFilter("[IsValid] = 1");
        builder.HasIndex(x => x.IdempotencyKey).IsUnique();
        builder.HasIndex(x => new { x.SourceWarehouseId, x.CreatedAt });
        builder.HasIndex(x => new { x.DestinationWarehouseId, x.CreatedAt });

        builder.HasOne(x => x.SourceWarehouse).WithMany(x => x.OutgoingTransfers)
            .HasForeignKey(x => x.SourceWarehouseId).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.DestinationWarehouse).WithMany(x => x.IncomingTransfers)
            .HasForeignKey(x => x.DestinationWarehouseId).OnDelete(DeleteBehavior.Restrict);
    }
}
