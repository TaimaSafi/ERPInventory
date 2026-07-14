using ERPInventory.Application.Features.Inventory.Reporting.Query.GetInventoryMovements;
using ERPInventory.Application.Features.Inventory.Reporting.Query.GetInventorySummary;
using ERPInventory.Application.Features.Inventory.Reporting.Query.GetStockOnHand;
using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Product;
using ERPInventory.Domain.Models.Purchase;
using ERPInventory.Domain.Models.Sale;
using ERPInventory.Domain.Models.Stock;
using ERPInventory.Domain.Models.Supplier;
using ERPInventory.Domain.Shared.Enum;
using ERPInventory.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERPInventory.Tests.Inventory.Reporting;

public sealed class ReportingTests
{
    [Fact]
    public async Task GetStockOnHand_ReturnsCurrentQuantitiesPerWarehouse()
    {
        var databaseName = $"ERPInventoryReportingStock_{Guid.NewGuid():N}";
        var options = CreateOptions(databaseName);

        try
        {
            var seed = await SeedAsync(options);

            await using var context = CreateContext(options);
            var handler = new GetStockOnHandHandler(context);

            var result = await handler.Handle(new GetStockOnHandQuery.Request(), CancellationToken.None);

            Assert.Equal(2, result.Data.TotalDataCount);

            var sourceWarehouseStock = result.Data.Data.Single(x => x.WarehouseId == seed.SourceWarehouseId);
            var destinationWarehouseStock = result.Data.Data.Single(x => x.WarehouseId == seed.DestinationWarehouseId);

            Assert.Equal(3, sourceWarehouseStock.OnHandQuantity);
            Assert.Equal(15, sourceWarehouseStock.InventoryValue);
            Assert.True(sourceWarehouseStock.IsLowStock);

            Assert.Equal(3, destinationWarehouseStock.OnHandQuantity);
            Assert.Equal(15, destinationWarehouseStock.InventoryValue);
            Assert.True(destinationWarehouseStock.IsLowStock);
        }
        finally
        {
            await DeleteDatabaseAsync(options);
        }
    }

    [Fact]
    public async Task GetStockOnHand_CalculatesLowStockPerWarehouseNotAcrossAllWarehouses()
    {
        var databaseName = $"ERPInventoryReportingLowStockWarehouse_{Guid.NewGuid():N}";
        var options = CreateOptions(databaseName);

        try
        {
            var seed = await SeedAsync(options);

            await using var context = CreateContext(options);
            var handler = new GetStockOnHandHandler(context);

            var result = await handler.Handle(new GetStockOnHandQuery.Request(), CancellationToken.None);
            var totalStock = result.Data.Data.Sum(x => x.OnHandQuantity);

            Assert.Equal(6, totalStock);
            Assert.All(result.Data.Data, stock =>
            {
                Assert.Equal(3, stock.OnHandQuantity);
                Assert.Equal(4, stock.LowStockThreshold);
                Assert.True(stock.IsLowStock);
            });
            Assert.Contains(result.Data.Data, x => x.WarehouseId == seed.SourceWarehouseId);
            Assert.Contains(result.Data.Data, x => x.WarehouseId == seed.DestinationWarehouseId);
        }
        finally
        {
            await DeleteDatabaseAsync(options);
        }
    }

    [Fact]
    public async Task GetInventoryMovements_ReturnsPurchaseSaleAndTransfersInOrder()
    {
        var databaseName = $"ERPInventoryReportingMovements_{Guid.NewGuid():N}";
        var options = CreateOptions(databaseName);

        try
        {
            await SeedAsync(options);

            await using var context = CreateContext(options);
            var handler = new GetInventoryMovementsHandler(context);

            var result = await handler.Handle(new GetInventoryMovementsQuery.Request
            {
                DateFrom = new DateTime(2026, 1, 1),
                DateTo = new DateTime(2026, 1, 15),
                PageNumber = 0,
                PageSize = 0
            }, CancellationToken.None);

            Assert.Equal(4, result.Data.TotalDataCount);
            Assert.Equal(
                [
                    InventoryMovementType.TransferIn,
                    InventoryMovementType.TransferOut,
                    InventoryMovementType.Sale,
                    InventoryMovementType.PurchaseReceipt
                ],
                result.Data.Data.Select(x => x.MovementType).ToArray());
        }
        finally
        {
            await DeleteDatabaseAsync(options);
        }
    }

    [Fact]
    public async Task GetInventorySummary_ReturnsExpectedTotals()
    {
        var databaseName = $"ERPInventoryReportingSummary_{Guid.NewGuid():N}";
        var options = CreateOptions(databaseName);

        try
        {
            await SeedAsync(options);

            await using var context = CreateContext(options);
            var handler = new GetInventorySummaryHandler(context);

            var result = await handler.Handle(new GetInventorySummaryQuery.Request
            {
                DateFrom = new DateTime(2026, 1, 1),
                DateTo = new DateTime(2026, 1, 15)
            }, CancellationToken.None);

            Assert.Equal(1, result.Data.PurchaseCount);
            Assert.Equal(10, result.Data.PurchasedQuantity);
            Assert.Equal(50, result.Data.PurchaseValue);
            Assert.Equal(1, result.Data.SaleCount);
            Assert.Equal(4, result.Data.SoldQuantity);
            Assert.Equal(40, result.Data.SalesRevenue);
            Assert.Equal(20, result.Data.SalesCost);
            Assert.Equal(20, result.Data.GrossProfit);
            Assert.Equal(1, result.Data.TransferCount);
            Assert.Equal(3, result.Data.TransferredQuantity);
            Assert.Equal(3, result.Data.TransferredInQuantity);
            Assert.Equal(3, result.Data.TransferredOutQuantity);
            Assert.Equal(6, result.Data.CurrentInventoryQuantity);
            Assert.Equal(30, result.Data.CurrentInventoryValue);
            Assert.Equal(2, result.Data.LowStockItemCount);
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

    private static async Task<(Guid SourceWarehouseId, Guid DestinationWarehouseId)> SeedAsync(
        DbContextOptions<AppDbContext> options)
    {
        await using var context = CreateContext(options);
        await context.Database.EnsureCreatedAsync();

        var sourceWarehouse = new WarehouseModel
        {
            Id = Guid.NewGuid(),
            Code = "WH-001",
            Name = "Main Warehouse"
        };
        var destinationWarehouse = new WarehouseModel
        {
            Id = Guid.NewGuid(),
            Code = "WH-002",
            Name = "Branch Warehouse"
        };
        var supplier = new SupplierModel
        {
            Id = Guid.NewGuid(),
            Code = "SUP-001",
            Name = "Main Supplier"
        };
        var category = new ProductCategoryModel
        {
            Id = Guid.NewGuid(),
            Name = "General"
        };
        var product = new ProductModel
        {
            Id = Guid.NewGuid(),
            Sku = "SKU-001",
            Name = "Test Product",
            ProductCategoryId = category.Id,
            LowStockThreshold = 4
        };

        var purchaseId = Guid.NewGuid();
        var purchaseLineId = Guid.NewGuid();
        var sourceBatchId = Guid.NewGuid();
        var saleId = Guid.NewGuid();
        var saleLineId = Guid.NewGuid();
        var stockTransferId = Guid.NewGuid();
        var stockTransferLineId = Guid.NewGuid();
        var destinationBatchId = Guid.NewGuid();

        var purchaseDate = new DateTime(2026, 1, 10, 9, 0, 0, DateTimeKind.Utc);
        var saleDate = new DateTime(2026, 1, 12, 11, 0, 0, DateTimeKind.Utc);
        var transferDate = new DateTime(2026, 1, 15, 14, 0, 0, DateTimeKind.Utc);

        await context.Warehouses.AddAsync(sourceWarehouse);
        await context.Warehouses.AddAsync(destinationWarehouse);
        await context.Suppliers.AddAsync(supplier);
        await context.ProductCategories.AddAsync(category);
        await context.Products.AddAsync(product);

        await context.Purchases.AddAsync(new PurchaseModel
        {
            Id = purchaseId,
            Reference = "PUR-001",
            ReceivedAt = purchaseDate,
            SupplierId = supplier.Id,
            WarehouseId = sourceWarehouse.Id
        });

        await context.PurchaseLines.AddAsync(new PurchaseLineModel
        {
            Id = purchaseLineId,
            PurchaseId = purchaseId,
            ProductId = product.Id,
            Quantity = 10,
            UnitCost = 5
        });

        await context.InventoryBatches.AddAsync(new InventoryBatchModel
        {
            Id = sourceBatchId,
            BatchNumber = "BATCH-001",
            OriginalQuantity = 10,
            RemainingQuantity = 3,
            UnitCost = 5,
            ReceivedAt = purchaseDate,
            WarehouseId = sourceWarehouse.Id,
            ProductId = product.Id,
            SupplierId = supplier.Id,
            PurchaseLineId = purchaseLineId
        });

        await context.Sales.AddAsync(new SaleModel
        {
            Id = saleId,
            Reference = "SAL-001",
            SoldAt = saleDate,
            WarehouseId = sourceWarehouse.Id
        });

        await context.SaleLines.AddAsync(new SaleLineModel
        {
            Id = saleLineId,
            SaleId = saleId,
            ProductId = product.Id,
            Quantity = 4,
            UnitPrice = 10
        });

        await context.StockAllocations.AddAsync(new StockAllocationModel
        {
            Id = Guid.NewGuid(),
            SaleLineId = saleLineId,
            InventoryBatchId = sourceBatchId,
            Quantity = 4,
            UnitCost = 5
        });

        await context.StockTransfers.AddAsync(new StockTransferModel
        {
            Id = stockTransferId,
            Reference = "TRF-001",
            IdempotencyKey = "REPORTING-KEY",
            Status = StockTransferStatus.Completed,
            CompletedAt = transferDate,
            SourceWarehouseId = sourceWarehouse.Id,
            DestinationWarehouseId = destinationWarehouse.Id
        });

        await context.StockTransferLines.AddAsync(new StockTransferLineModel
        {
            Id = stockTransferLineId,
            StockTransferId = stockTransferId,
            ProductId = product.Id,
            Quantity = 3
        });

        await context.InventoryBatches.AddAsync(new InventoryBatchModel
        {
            Id = destinationBatchId,
            BatchNumber = "TRANSFER-001",
            OriginalQuantity = 3,
            RemainingQuantity = 3,
            UnitCost = 5,
            ReceivedAt = transferDate,
            WarehouseId = destinationWarehouse.Id,
            ProductId = product.Id,
            SupplierId = supplier.Id
        });

        await context.StockTransferAllocations.AddAsync(new StockTransferAllocationModel
        {
            Id = Guid.NewGuid(),
            StockTransferLineId = stockTransferLineId,
            SourceInventoryBatchId = sourceBatchId,
            DestinationInventoryBatchId = destinationBatchId,
            Quantity = 3
        });

        await context.SaveChangesAsync();

        return (sourceWarehouse.Id, destinationWarehouse.Id);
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
}
