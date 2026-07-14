using ERPInventory.Application.Features.Inventory.Purchase.Command.Receive;
using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Product;
using ERPInventory.Domain.Models.Supplier;
using ERPInventory.Domain.Shared.Enum;
using ERPInventory.Infrastructure.Data;
using ERPInventory.Tests.Inventory.Realtime;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERPInventory.Tests.Inventory.Purchase;

public sealed class ReceivePurchaseTests
{
    [Fact]
    public async Task ReceivePurchase_CreatesPurchaseLinesInventoryBatchesAndStockNotification()
    {
        var databaseName = $"ERPInventoryPurchaseReceive_{Guid.NewGuid():N}";
        var options = CreateOptions(databaseName);

        try
        {
            var seed = await SeedAsync(options);

            await using var context = CreateContext(options);
            var notifier = new RecordingInventoryRealtimeNotifier();
            var handler = new ReceivePurchaseHandler(context, notifier);

            var result = await handler.Handle(new ReceivePurchaseCommand.Request
            {
                Reference = " pur-001 ",
                ReceivedAt = new DateTime(2026, 1, 10, 8, 0, 0, DateTimeKind.Utc),
                SupplierId = seed.SupplierId,
                WarehouseId = seed.WarehouseId,
                Lines =
                [
                    new ReceivePurchaseCommand.LineRequest
                    {
                        ProductId = seed.FirstProductId,
                        Quantity = 10,
                        UnitCost = 5
                    },
                    new ReceivePurchaseCommand.LineRequest
                    {
                        ProductId = seed.SecondProductId,
                        Quantity = 7,
                        UnitCost = 3
                    }
                ]
            }, CancellationToken.None);

            Assert.Equal("PUR-001", result.Data.Reference);
            Assert.Equal(2, result.Data.Batches.Count);
            Assert.Equal(1, await context.Purchases.CountAsync());
            Assert.Equal(2, await context.PurchaseLines.CountAsync());
            Assert.Equal(2, await context.InventoryBatches.CountAsync());

            var batches = await context.InventoryBatches
                .AsNoTracking()
                .OrderBy(x => x.ProductId)
                .ToListAsync();

            Assert.All(batches, batch =>
            {
                Assert.Equal(batch.OriginalQuantity, batch.RemainingQuantity);
                Assert.Equal(seed.SupplierId, batch.SupplierId);
                Assert.Equal(seed.WarehouseId, batch.WarehouseId);
                Assert.StartsWith("BATCH-20260110-", batch.BatchNumber);
            });

            Assert.Equal(2, notifier.Changes.Count);
            Assert.All(notifier.Changes, change =>
            {
                Assert.Equal(seed.WarehouseId, change.WarehouseId);
                Assert.Equal(InventoryMovementType.PurchaseReceipt, change.MovementType);
            });
            Assert.Contains(notifier.Changes, x => x.ProductId == seed.FirstProductId && x.QuantityChange == 10);
            Assert.Contains(notifier.Changes, x => x.ProductId == seed.SecondProductId && x.QuantityChange == 7);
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

    private static async Task<SeedData> SeedAsync(DbContextOptions<AppDbContext> options)
    {
        await using var context = CreateContext(options);
        await context.Database.EnsureCreatedAsync();

        var warehouse = new WarehouseModel { Id = Guid.NewGuid(), Code = "WH-PUR", Name = "Purchase warehouse" };
        var supplier = new SupplierModel { Id = Guid.NewGuid(), Code = "SUP-PUR", Name = "Purchase supplier" };
        var category = new ProductCategoryModel { Id = Guid.NewGuid(), Name = "Purchase category" };
        var firstProduct = new ProductModel
        {
            Id = Guid.NewGuid(),
            Sku = "SKU-PUR-1",
            Name = "Purchase product 1",
            ProductCategoryId = category.Id
        };
        var secondProduct = new ProductModel
        {
            Id = Guid.NewGuid(),
            Sku = "SKU-PUR-2",
            Name = "Purchase product 2",
            ProductCategoryId = category.Id
        };

        await context.Warehouses.AddAsync(warehouse);
        await context.Suppliers.AddAsync(supplier);
        await context.ProductCategories.AddAsync(category);
        await context.Products.AddRangeAsync(firstProduct, secondProduct);
        await context.SaveChangesAsync();

        return new SeedData(warehouse.Id, supplier.Id, firstProduct.Id, secondProduct.Id);
    }

    private static async Task DeleteDatabaseAsync(DbContextOptions<AppDbContext> options)
    {
        try
        {
            await using var context = CreateContext(options);
            await context.Database.EnsureDeletedAsync();
        }
        catch (SqlException)
        {
        }
    }

    private sealed record SeedData(
        Guid WarehouseId,
        Guid SupplierId,
        Guid FirstProductId,
        Guid SecondProductId);
}
