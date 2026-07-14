using ERPInventory.Application.Features.Inventory.Sale.Command.Create;
using ERPInventory.Domain.Base;
using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Product;
using ERPInventory.Domain.Models.Supplier;
using ERPInventory.Domain.Shared.Enum;
using ERPInventory.Infrastructure.Data;
using ERPInventory.Tests.Inventory.Realtime;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERPInventory.Tests.Inventory.Sale;

public sealed class CreateSaleConcurrencyTests
{
    [Fact]
    public async Task CreateSale_ConsumesInventoryBatchesInFifoOrder()
    {
        var databaseName = $"ERPInventoryFifoTests_{Guid.NewGuid():N}";
        var options = CreateOptions(databaseName);

        try
        {
            var seed = await SeedAsync(options, 5, 5);

            await using var context = CreateContext(options);
            var notifier = new RecordingInventoryRealtimeNotifier();
            var handler = new CreateSaleHandler(context, notifier);

            await handler.Handle(CreateRequest("SALE-FIFO", seed.WarehouseId, seed.ProductId, 7), CancellationToken.None);

            var batches = await context.InventoryBatches
                .AsNoTracking()
                .OrderBy(x => x.ReceivedAt)
                .ToListAsync();

            Assert.Equal(0, batches[0].RemainingQuantity);
            Assert.Equal(3, batches[1].RemainingQuantity);

            var allocations = await context.StockAllocations
                .AsNoTracking()
                .OrderBy(x => x.InventoryBatch.ReceivedAt)
                .ToListAsync();

            Assert.Equal(5, allocations[0].Quantity);
            Assert.Equal(2, allocations[1].Quantity);
            Assert.Single(notifier.Changes);
            Assert.Equal(-7, notifier.Changes[0].QuantityChange);
            Assert.Equal(InventoryMovementType.Sale, notifier.Changes[0].MovementType);
        }
        finally
        {
            await DeleteDatabaseAsync(options);
        }
    }

    [Fact]
    public async Task TwoConcurrentSales_CannotMakeInventoryNegative()
    {
        var databaseName = $"ERPInventoryConcurrencyTests_{Guid.NewGuid():N}";
        var options = CreateOptions(databaseName);

        try
        {
            var seed = await SeedAsync(options, 10);

            var firstSale = ExecuteSaleAsync(options, CreateRequest("SALE-CONCURRENT-1", seed.WarehouseId, seed.ProductId, 7));
            var secondSale = ExecuteSaleAsync(options, CreateRequest("SALE-CONCURRENT-2", seed.WarehouseId, seed.ProductId, 7));

            var results = await Task.WhenAll(CaptureAsync(firstSale), CaptureAsync(secondSale));

            Assert.Single(results.Where(x => x is null));
            Assert.Single(results.Where(x => x is not null));

            await using var verificationContext = CreateContext(options);
            var remainingQuantity = await verificationContext.InventoryBatches
                .AsNoTracking()
                .SumAsync(x => x.RemainingQuantity);
            var soldQuantity = await verificationContext.StockAllocations
                .AsNoTracking()
                .SumAsync(x => x.Quantity);

            Assert.Equal(3, remainingQuantity);
            Assert.Equal(7, soldQuantity);
            Assert.DoesNotContain(
                await verificationContext.InventoryBatches.AsNoTracking().ToListAsync(),
                x => x.RemainingQuantity < 0);
        }
        finally
        {
            await DeleteDatabaseAsync(options);
        }
    }

    [Fact]
    public async Task CreateSale_WhenStockIsInsufficient_DoesNotCreateSaleOrMakeInventoryNegative()
    {
        var databaseName = $"ERPInventoryInsufficientStockTests_{Guid.NewGuid():N}";
        var options = CreateOptions(databaseName);

        try
        {
            var seed = await SeedAsync(options, 5);

            await using var context = CreateContext(options);
            var handler = new CreateSaleHandler(context, new RecordingInventoryRealtimeNotifier());

            var exception = await Assert.ThrowsAsync<BadRequestException>(() =>
                handler.Handle(CreateRequest("SALE-INSUFFICIENT", seed.WarehouseId, seed.ProductId, 7), CancellationToken.None));

            Assert.Equal(ErrorMessages.InsufficientStock, exception.Message);
            Assert.Equal(0, await context.Sales.CountAsync());
            Assert.Equal(0, await context.StockAllocations.CountAsync());
            Assert.Equal(5, await context.InventoryBatches.SumAsync(x => x.RemainingQuantity));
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

    private static async Task<(Guid WarehouseId, Guid ProductId)> SeedAsync(
        DbContextOptions<AppDbContext> options,
        params decimal[] batchQuantities)
    {
        await using var context = CreateContext(options);
        await context.Database.EnsureCreatedAsync();

        var warehouse = new WarehouseModel { Id = Guid.NewGuid(), Code = "WH-TEST", Name = "Test warehouse" };
        var supplier = new SupplierModel { Id = Guid.NewGuid(), Code = "SUP-TEST", Name = "Test supplier" };
        var category = new ProductCategoryModel { Id = Guid.NewGuid(), Name = "Test category" };
        var product = new ProductModel
        {
            Id = Guid.NewGuid(),
            Sku = "SKU-TEST",
            Name = "Test product",
            ProductCategoryId = category.Id
        };

        await context.Warehouses.AddAsync(warehouse);
        await context.Suppliers.AddAsync(supplier);
        await context.ProductCategories.AddAsync(category);
        await context.Products.AddAsync(product);

        for (var index = 0; index < batchQuantities.Length; index++)
        {
            var quantity = batchQuantities[index];

            await context.InventoryBatches.AddAsync(new InventoryBatchModel
            {
                Id = Guid.NewGuid(),
                BatchNumber = $"TEST-BATCH-{index + 1}",
                OriginalQuantity = quantity,
                RemainingQuantity = quantity,
                UnitCost = 10 + index,
                ReceivedAt = DateTime.UtcNow.AddDays(-(batchQuantities.Length - index)),
                WarehouseId = warehouse.Id,
                ProductId = product.Id,
                SupplierId = supplier.Id
            });
        }

        await context.SaveChangesAsync();

        return (warehouse.Id, product.Id);
    }

    private static CreateSaleCommand.Request CreateRequest(
        string reference,
        Guid warehouseId,
        Guid productId,
        decimal quantity) =>
        new()
        {
            Reference = reference,
            SoldAt = DateTime.UtcNow,
            WarehouseId = warehouseId,
            Lines =
            [
                new CreateSaleCommand.LineRequest
                {
                    ProductId = productId,
                    Quantity = quantity,
                    UnitPrice = 20
                }
            ]
        };

    private static async Task ExecuteSaleAsync(
        DbContextOptions<AppDbContext> options,
        CreateSaleCommand.Request request)
    {
        await using var context = CreateContext(options);
        var handler = new CreateSaleHandler(context, new RecordingInventoryRealtimeNotifier());

        await handler.Handle(request, CancellationToken.None);
    }

    private static async Task<Exception?> CaptureAsync(Task operation)
    {
        try
        {
            await operation;
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    private static async Task DeleteDatabaseAsync(DbContextOptions<AppDbContext> options)
    {
        await using var context = CreateContext(options);
        await context.Database.EnsureDeletedAsync();
    }
}
