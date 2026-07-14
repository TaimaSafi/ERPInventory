using ERPInventory.Application.Features.Inventory.StockTransfer.Command.Create;
using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Product;
using ERPInventory.Domain.Models.Supplier;
using ERPInventory.Domain.Shared.Enum;
using ERPInventory.Infrastructure.Data;
using ERPInventory.Tests.Inventory.Realtime;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERPInventory.Tests.Inventory.StockTransfer;

public sealed class CreateStockTransferTests
{
    [Fact]
    public async Task CreateStockTransfer_UsesFifoAndCreatesDestinationBatches()
    {
        var databaseName = $"ERPInventoryTransferFifoTests_{Guid.NewGuid():N}";
        var options = CreateOptions(databaseName);

        try
        {
            var seed = await SeedAsync(options, 5, 5);

            await using var context = CreateContext(options);
            var notifier = new RecordingInventoryRealtimeNotifier();
            var handler = new CreateStockTransferHandler(context, notifier);

            var result = await handler.Handle(
                CreateRequest("TRANSFER-FIFO", "transfer-fifo-key", seed, 7),
                CancellationToken.None);

            var sourceBatches = await context.InventoryBatches
                .AsNoTracking()
                .Where(x => x.WarehouseId == seed.SourceWarehouseId)
                .OrderBy(x => x.ReceivedAt)
                .ToListAsync();
            var destinationBatches = await context.InventoryBatches
                .AsNoTracking()
                .Where(x => x.WarehouseId == seed.DestinationWarehouseId)
                .OrderBy(x => x.UnitCost)
                .ToListAsync();

            Assert.Equal(0, sourceBatches[0].RemainingQuantity);
            Assert.Equal(3, sourceBatches[1].RemainingQuantity);
            Assert.Equal(2, destinationBatches.Count);
            Assert.Equal(7, destinationBatches.Sum(x => x.RemainingQuantity));
            Assert.Equal(5, destinationBatches[0].RemainingQuantity);
            Assert.Equal(2, destinationBatches[1].RemainingQuantity);
            Assert.Equal(2, result.Data.Allocations.Count);
            Assert.Equal(2, notifier.Changes.Count);
            Assert.Contains(notifier.Changes, x =>
                x.WarehouseId == seed.SourceWarehouseId &&
                x.QuantityChange == -7 &&
                x.MovementType == InventoryMovementType.TransferOut);
            Assert.Contains(notifier.Changes, x =>
                x.WarehouseId == seed.DestinationWarehouseId &&
                x.QuantityChange == 7 &&
                x.MovementType == InventoryMovementType.TransferIn);
        }
        finally
        {
            await DeleteDatabaseAsync(options);
        }
    }

    [Fact]
    public async Task TwoConcurrentRequestsWithSameIdempotencyKey_TransferStockOnce()
    {
        var databaseName = $"ERPInventoryTransferIdempotencyTests_{Guid.NewGuid():N}";
        var options = CreateOptions(databaseName);

        try
        {
            var seed = await SeedAsync(options, 7);
            var firstRequest = CreateRequest("TRANSFER-IDEMPOTENT", "same-transfer-key", seed, 7);
            var secondRequest = CreateRequest("TRANSFER-IDEMPOTENT", "same-transfer-key", seed, 7);

            var results = await Task.WhenAll(
                ExecuteTransferAsync(options, firstRequest),
                ExecuteTransferAsync(options, secondRequest));

            Assert.Equal(results[0].StockTransferId, results[1].StockTransferId);

            await using var verificationContext = CreateContext(options);
            Assert.Equal(1, await verificationContext.StockTransfers.CountAsync());
            Assert.Equal(
                0,
                await verificationContext.InventoryBatches
                    .Where(x => x.WarehouseId == seed.SourceWarehouseId)
                    .SumAsync(x => x.RemainingQuantity));
            Assert.Equal(
                7,
                await verificationContext.InventoryBatches
                    .Where(x => x.WarehouseId == seed.DestinationWarehouseId)
                    .SumAsync(x => x.RemainingQuantity));
        }
        finally
        {
            await DeleteDatabaseAsync(options);
        }
    }

    private static DbContextOptions<AppDbContext> CreateOptions(string databaseName) =>
        new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer($"Server=(localdb)\\ProjectModels;Database={databaseName};Trusted_Connection=True;TrustServerCertificate=True")
            .Options;

    private static AppDbContext CreateContext(DbContextOptions<AppDbContext> options) =>
        new(options, new HttpContextAccessor());

    private static async Task<SeedData> SeedAsync(
        DbContextOptions<AppDbContext> options,
        params decimal[] batchQuantities)
    {
        await using var context = CreateContext(options);
        await context.Database.EnsureCreatedAsync();

        var sourceWarehouse = new WarehouseModel { Id = Guid.NewGuid(), Code = "WH-SOURCE", Name = "Source warehouse" };
        var destinationWarehouse = new WarehouseModel { Id = Guid.NewGuid(), Code = "WH-DEST", Name = "Destination warehouse" };
        var supplier = new SupplierModel { Id = Guid.NewGuid(), Code = "SUP-TRANSFER", Name = "Transfer supplier" };
        var category = new ProductCategoryModel { Id = Guid.NewGuid(), Name = "Transfer category" };
        var product = new ProductModel
        {
            Id = Guid.NewGuid(),
            Sku = "SKU-TRANSFER",
            Name = "Transfer product",
            ProductCategoryId = category.Id
        };

        await context.Warehouses.AddRangeAsync(sourceWarehouse, destinationWarehouse);
        await context.Suppliers.AddAsync(supplier);
        await context.ProductCategories.AddAsync(category);
        await context.Products.AddAsync(product);

        for (var index = 0; index < batchQuantities.Length; index++)
        {
            var quantity = batchQuantities[index];

            await context.InventoryBatches.AddAsync(new InventoryBatchModel
            {
                Id = Guid.NewGuid(),
                BatchNumber = $"TRANSFER-SOURCE-BATCH-{index + 1}",
                OriginalQuantity = quantity,
                RemainingQuantity = quantity,
                UnitCost = 10 + index,
                ReceivedAt = DateTime.UtcNow.AddDays(-(batchQuantities.Length - index)),
                WarehouseId = sourceWarehouse.Id,
                ProductId = product.Id,
                SupplierId = supplier.Id
            });
        }

        await context.SaveChangesAsync();

        return new SeedData(sourceWarehouse.Id, destinationWarehouse.Id, product.Id);
    }

    private static CreateStockTransferCommand.Request CreateRequest(
        string reference,
        string idempotencyKey,
        SeedData seed,
        decimal quantity) =>
        new()
        {
            Reference = reference,
            IdempotencyKey = idempotencyKey,
            SourceWarehouseId = seed.SourceWarehouseId,
            DestinationWarehouseId = seed.DestinationWarehouseId,
            Lines =
            [
                new CreateStockTransferCommand.LineRequest
                {
                    ProductId = seed.ProductId,
                    Quantity = quantity
                }
            ]
        };

    private static async Task<CreateStockTransferCommand.Response> ExecuteTransferAsync(
        DbContextOptions<AppDbContext> options,
        CreateStockTransferCommand.Request request)
    {
        await using var context = CreateContext(options);
        var handler = new CreateStockTransferHandler(context, new RecordingInventoryRealtimeNotifier());

        return (await handler.Handle(request, CancellationToken.None)).Data;
    }

    private static async Task DeleteDatabaseAsync(DbContextOptions<AppDbContext> options)
    {
        await using var context = CreateContext(options);
        await context.Database.EnsureDeletedAsync();
    }

    private sealed record SeedData(Guid SourceWarehouseId, Guid DestinationWarehouseId, Guid ProductId);
}
