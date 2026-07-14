using ERPInventory.Application.Services.Helper;
using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Product;
using ERPInventory.Domain.Models.Purchase;
using ERPInventory.Domain.Models.Sale;
using ERPInventory.Domain.Models.Stock;
using ERPInventory.Domain.Models.Supplier;
using ERPInventory.Domain.Models.User;
using ERPInventory.Domain.Shared.Enum;
using ERPInventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ERPInventory.Infrastructure.Seeder;

public static class SeedMethods
{

    public static async Task SeedInventoryData(AppDbContext context)
    {
        var warehouses = new[]
        {
            new WarehouseModel { Code = "WH-MAIN", Name = "Main Warehouse" },
            new WarehouseModel { Code = "WH-BRANCH", Name = "Branch Warehouse" }
        };

        var existingWarehouseCodes = await context.Warehouses
            .IgnoreQueryFilters()
            .Select(x => x.Code)
            .ToHashSetAsync();

        await context.Warehouses.AddRangeAsync(
            warehouses.Where(x => !existingWarehouseCodes.Contains(x.Code)));

        var suppliers = new[]
        {
            new SupplierModel
            {
                Code = "SUP-LOCAL",
                Name = "Local Supplies Co.",
                PhoneNumber = "+90-555-100-1001",
                Email = "sales@localsupplies.test"
            },
            new SupplierModel
            {
                Code = "SUP-GLOBAL",
                Name = "Global Trading Co.",
                PhoneNumber = "+90-555-100-1002",
                Email = "sales@globaltrading.test"
            }
        };

        var existingSupplierCodes = await context.Suppliers
            .IgnoreQueryFilters()
            .Select(x => x.Code)
            .ToHashSetAsync();

        await context.Suppliers.AddRangeAsync(
            suppliers.Where(x => !existingSupplierCodes.Contains(x.Code)));

        var categoryNames = new[] { "Electronics", "Office Supplies", "Food & Beverages" };
        var existingCategoryNames = await context.ProductCategories
            .IgnoreQueryFilters()
            .Select(x => x.Name)
            .ToHashSetAsync();

        await context.ProductCategories.AddRangeAsync(categoryNames
            .Where(name => !existingCategoryNames.Contains(name))
            .Select(name => new ProductCategoryModel { Name = name }));

        await context.SaveChangesAsync();

        var categories = await context.ProductCategories
            .IgnoreQueryFilters()
            .Where(x => categoryNames.Contains(x.Name))
            .ToDictionaryAsync(x => x.Name, x => x.Id);

        var products = new[]
        {
            new ProductModel
            {
                Sku = "ELEC-LAPTOP-001", Name = "Business Laptop",
                ProductCategoryId = categories["Electronics"], LowStockThreshold = 5
            },
            new ProductModel
            {
                Sku = "ELEC-MOUSE-001", Name = "Wireless Mouse",
                ProductCategoryId = categories["Electronics"], LowStockThreshold = 15
            },
            new ProductModel
            {
                Sku = "OFF-PAPER-A4-001", Name = "A4 Paper Box",
                ProductCategoryId = categories["Office Supplies"], LowStockThreshold = 20
            },
            new ProductModel
            {
                Sku = "OFF-PEN-BLUE-001", Name = "Blue Ballpoint Pen",
                ProductCategoryId = categories["Office Supplies"], LowStockThreshold = 50
            },
            new ProductModel
            {
                Sku = "FOOD-WATER-001", Name = "Mineral Water Pack",
                ProductCategoryId = categories["Food & Beverages"], LowStockThreshold = 30
            },
            new ProductModel
            {
                Sku = "FOOD-COFFEE-001", Name = "Ground Coffee 500g",
                ProductCategoryId = categories["Food & Beverages"], LowStockThreshold = 10
            }
        };

        var existingSkus = await context.Products
            .IgnoreQueryFilters()
            .Select(x => x.Sku)
            .ToHashSetAsync();

        await context.Products.AddRangeAsync(products.Where(x => !existingSkus.Contains(x.Sku)));
        await context.SaveChangesAsync();
    }

    public static async Task SeedInventoryTransactions(AppDbContext context)
    {
        const string purchaseReference = "SEED-PUR-001";
        const string saleReference = "SEED-SAL-001";
        const string transferReference = "SEED-TRF-001";
        const string transferIdempotencyKey = "SEED-TRANSFER-001";

        var adminUserId = await context.User
            .Where(x => x.Email == "admin@gmail.com")
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync();

        var mainWarehouseId = await context.Warehouses
            .Where(x => x.Code == "WH-MAIN")
            .Select(x => x.Id)
            .SingleAsync();
        var branchWarehouseId = await context.Warehouses
            .Where(x => x.Code == "WH-BRANCH")
            .Select(x => x.Id)
            .SingleAsync();
        var supplierId = await context.Suppliers
            .Where(x => x.Code == "SUP-LOCAL")
            .Select(x => x.Id)
            .SingleAsync();

        var productIds = await context.Products
            .Where(x => x.Sku == "ELEC-LAPTOP-001" || x.Sku == "ELEC-MOUSE-001")
            .ToDictionaryAsync(x => x.Sku, x => x.Id);

        var receivedAt = DateTime.UtcNow.Date.AddDays(-10).AddHours(9);
        var soldAt = DateTime.UtcNow.Date.AddDays(-6).AddHours(11);
        var transferredAt = DateTime.UtcNow.Date.AddDays(-3).AddHours(14);

        if (!await context.Purchases.IgnoreQueryFilters().AnyAsync(x => x.Reference == purchaseReference))
        {
            var purchaseId = Guid.NewGuid();
            var laptopLineId = Guid.NewGuid();
            var mouseLineId = Guid.NewGuid();

            await context.Purchases.AddAsync(new PurchaseModel
            {
                Id = purchaseId,
                Reference = purchaseReference,
                ReceivedAt = receivedAt,
                SupplierId = supplierId,
                WarehouseId = mainWarehouseId
            });

            await context.PurchaseLines.AddRangeAsync(
                new PurchaseLineModel
                {
                    Id = laptopLineId,
                    PurchaseId = purchaseId,
                    ProductId = productIds["ELEC-LAPTOP-001"],
                    Quantity = 25,
                    UnitCost = 850
                },
                new PurchaseLineModel
                {
                    Id = mouseLineId,
                    PurchaseId = purchaseId,
                    ProductId = productIds["ELEC-MOUSE-001"],
                    Quantity = 80,
                    UnitCost = 18
                });

            await context.InventoryBatches.AddRangeAsync(
                new InventoryBatchModel
                {
                    Id = Guid.NewGuid(),
                    BatchNumber = "SEED-BATCH-LAPTOP-001",
                    OriginalQuantity = 25,
                    RemainingQuantity = 25,
                    UnitCost = 850,
                    ReceivedAt = receivedAt,
                    WarehouseId = mainWarehouseId,
                    ProductId = productIds["ELEC-LAPTOP-001"],
                    SupplierId = supplierId,
                    PurchaseLineId = laptopLineId
                },
                new InventoryBatchModel
                {
                    Id = Guid.NewGuid(),
                    BatchNumber = "SEED-BATCH-MOUSE-001",
                    OriginalQuantity = 80,
                    RemainingQuantity = 80,
                    UnitCost = 18,
                    ReceivedAt = receivedAt,
                    WarehouseId = mainWarehouseId,
                    ProductId = productIds["ELEC-MOUSE-001"],
                    SupplierId = supplierId,
                    PurchaseLineId = mouseLineId
                });

            await context.SaveChangesAsync();
        }

        var sourceBatches = await context.InventoryBatches
            .Where(x => x.BatchNumber == "SEED-BATCH-LAPTOP-001" ||
                        x.BatchNumber == "SEED-BATCH-MOUSE-001")
            .ToDictionaryAsync(x => x.ProductId);

        if (!await context.Sales.IgnoreQueryFilters().AnyAsync(x => x.Reference == saleReference))
        {
            var saleId = Guid.NewGuid();
            var laptopSaleLineId = Guid.NewGuid();
            var mouseSaleLineId = Guid.NewGuid();
            var laptopBatch = sourceBatches[productIds["ELEC-LAPTOP-001"]];
            var mouseBatch = sourceBatches[productIds["ELEC-MOUSE-001"]];

            laptopBatch.RemainingQuantity -= 2;
            mouseBatch.RemainingQuantity -= 10;

            await context.Sales.AddAsync(new SaleModel
            {
                Id = saleId,
                Reference = saleReference,
                SoldAt = soldAt,
                WarehouseId = mainWarehouseId
            });

            await context.SaleLines.AddRangeAsync(
                new SaleLineModel
                {
                    Id = laptopSaleLineId,
                    SaleId = saleId,
                    ProductId = productIds["ELEC-LAPTOP-001"],
                    Quantity = 2,
                    UnitPrice = 1_050
                },
                new SaleLineModel
                {
                    Id = mouseSaleLineId,
                    SaleId = saleId,
                    ProductId = productIds["ELEC-MOUSE-001"],
                    Quantity = 10,
                    UnitPrice = 30
                });

            await context.StockAllocations.AddRangeAsync(
                new StockAllocationModel
                {
                    Id = Guid.NewGuid(),
                    SaleLineId = laptopSaleLineId,
                    InventoryBatchId = laptopBatch.Id,
                    Quantity = 2,
                    UnitCost = laptopBatch.UnitCost
                },
                new StockAllocationModel
                {
                    Id = Guid.NewGuid(),
                    SaleLineId = mouseSaleLineId,
                    InventoryBatchId = mouseBatch.Id,
                    Quantity = 10,
                    UnitCost = mouseBatch.UnitCost
                });

            await context.SaveChangesAsync();
        }

        if (!await context.StockTransfers.IgnoreQueryFilters().AnyAsync(x => x.Reference == transferReference))
        {
            var transferId = Guid.NewGuid();
            var laptopTransferLineId = Guid.NewGuid();
            var mouseTransferLineId = Guid.NewGuid();
            var laptopSourceBatch = sourceBatches[productIds["ELEC-LAPTOP-001"]];
            var mouseSourceBatch = sourceBatches[productIds["ELEC-MOUSE-001"]];
            var laptopDestinationBatchId = Guid.NewGuid();
            var mouseDestinationBatchId = Guid.NewGuid();

            laptopSourceBatch.RemainingQuantity -= 5;
            mouseSourceBatch.RemainingQuantity -= 20;

            await context.StockTransfers.AddAsync(new StockTransferModel
            {
                Id = transferId,
                Reference = transferReference,
                IdempotencyKey = transferIdempotencyKey,
                Status = StockTransferStatus.Completed,
                CompletedAt = transferredAt,
                SourceWarehouseId = mainWarehouseId,
                DestinationWarehouseId = branchWarehouseId
            });

            await context.StockTransferLines.AddRangeAsync(
                new StockTransferLineModel
                {
                    Id = laptopTransferLineId,
                    StockTransferId = transferId,
                    ProductId = productIds["ELEC-LAPTOP-001"],
                    Quantity = 5
                },
                new StockTransferLineModel
                {
                    Id = mouseTransferLineId,
                    StockTransferId = transferId,
                    ProductId = productIds["ELEC-MOUSE-001"],
                    Quantity = 20
                });

            await context.InventoryBatches.AddRangeAsync(
                new InventoryBatchModel
                {
                    Id = laptopDestinationBatchId,
                    BatchNumber = "SEED-TRANSFER-LAPTOP-001",
                    OriginalQuantity = 5,
                    RemainingQuantity = 5,
                    UnitCost = laptopSourceBatch.UnitCost,
                    ReceivedAt = transferredAt,
                    WarehouseId = branchWarehouseId,
                    ProductId = laptopSourceBatch.ProductId,
                    SupplierId = laptopSourceBatch.SupplierId
                },
                new InventoryBatchModel
                {
                    Id = mouseDestinationBatchId,
                    BatchNumber = "SEED-TRANSFER-MOUSE-001",
                    OriginalQuantity = 20,
                    RemainingQuantity = 20,
                    UnitCost = mouseSourceBatch.UnitCost,
                    ReceivedAt = transferredAt,
                    WarehouseId = branchWarehouseId,
                    ProductId = mouseSourceBatch.ProductId,
                    SupplierId = mouseSourceBatch.SupplierId
                });

            await context.StockTransferAllocations.AddRangeAsync(
                new StockTransferAllocationModel
                {
                    Id = Guid.NewGuid(),
                    StockTransferLineId = laptopTransferLineId,
                    SourceInventoryBatchId = laptopSourceBatch.Id,
                    DestinationInventoryBatchId = laptopDestinationBatchId,
                    Quantity = 5
                },
                new StockTransferAllocationModel
                {
                    Id = Guid.NewGuid(),
                    StockTransferLineId = mouseTransferLineId,
                    SourceInventoryBatchId = mouseSourceBatch.Id,
                    DestinationInventoryBatchId = mouseDestinationBatchId,
                    Quantity = 20
                });

            await context.SaveChangesAsync();
        }

        if (adminUserId.HasValue)
        {
            await context.Purchases.Where(x => x.Reference == purchaseReference)
                .ExecuteUpdateAsync(x => x.SetProperty(p => p.CreatedById, adminUserId));
            await context.Sales.Where(x => x.Reference == saleReference)
                .ExecuteUpdateAsync(x => x.SetProperty(s => s.CreatedById, adminUserId));
            await context.StockTransfers.Where(x => x.Reference == transferReference)
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.CreatedById, adminUserId));
        }
    }

    public static async Task SeedUsers(AppDbContext context)
    {
        const string adminUserName = "admin@gmail.com";

        var adminUser = await context.User.FirstOrDefaultAsync(u => u.Email == adminUserName);

        if (adminUser is null)
        {

            // var hashPassword = HashPassword("Aaa@1234");

            adminUser = new UserModel
            {
                Email = adminUserName,
                Password = PasswordHelper.HashPassword("Aaa@1234"),
                IsEmailConfirmed = true,
                FirstName = "System",
                LastName = "Admin"
            };

            context.User.Add(adminUser);
            await context.SaveChangesAsync();
        }
        else if (string.IsNullOrWhiteSpace(adminUser.FirstName) || string.IsNullOrWhiteSpace(adminUser.LastName))
        {
            adminUser.FirstName = "System";
            adminUser.LastName = "Admin";
            await context.SaveChangesAsync();
        }
    }
    public static async Task SeedFunctions(AppDbContext context)
    {
        try
        {
            string sqlScript = @"
        CREATE OR ALTER FUNCTION dbo.Search (
            @jsonContent NVARCHAR(MAX),
            @searchTerm NVARCHAR(255)
        )
        RETURNS BIT
        AS
        BEGIN
            IF @searchTerm IS NULL OR @searchTerm = ''
                RETURN 1;

            SET @searchTerm = LOWER(@searchTerm);

            IF CHARINDEX(@searchTerm, LOWER(ISNULL(JSON_VALUE(@jsonContent, '$.value'), ''))) > 0
                RETURN 1;

            RETURN 0;
        END;";

            await context.Database.ExecuteSqlRawAsync(sqlScript);


            string equalsScript = @"
        CREATE OR ALTER FUNCTION dbo.IsEquals (
            @jsonContent NVARCHAR(MAX),
            @searchTerm NVARCHAR(255)
        )
        RETURNS BIT
        AS
        BEGIN
            IF @searchTerm IS NULL
                RETURN 1;

            SET @searchTerm = LOWER(@searchTerm);

            IF @searchTerm = LOWER(ISNULL(JSON_VALUE(@jsonContent, '$.value'), ''))
                RETURN 1;

            RETURN 0;
        END;";

            await context.Database.ExecuteSqlRawAsync(equalsScript);


            string notEqualsScript = @"
        CREATE OR ALTER FUNCTION dbo.IsNotEquals (
            @jsonContent NVARCHAR(MAX),
            @searchTerm NVARCHAR(255)
        )
        RETURNS BIT
        AS
        BEGIN
            IF @searchTerm IS NULL
                RETURN 1;

            SET @searchTerm = LOWER(@searchTerm);

            IF @searchTerm = LOWER(ISNULL(JSON_VALUE(@jsonContent, '$.value'), ''))
                RETURN 0;

            RETURN 1;
        END;";

            await context.Database.ExecuteSqlRawAsync(notEqualsScript);


            string getValueScript = @"
        CREATE OR ALTER FUNCTION dbo.ToDto (
            @jsonContent NVARCHAR(MAX)
        )
        RETURNS NVARCHAR(MAX)
        AS
        BEGIN
            RETURN JSON_VALUE(@jsonContent, '$.value');
        END;";

            await context.Database.ExecuteSqlRawAsync(getValueScript);


            string startsWithScript = @"
        CREATE OR ALTER FUNCTION dbo.StartsWith (
            @jsonContent NVARCHAR(MAX),
            @searchTerm NVARCHAR(255)
        )
        RETURNS BIT
        AS
        BEGIN
            IF @searchTerm IS NULL
                RETURN 1;

            SET @searchTerm = LOWER(@searchTerm) + '%';

            IF LOWER(ISNULL(JSON_VALUE(@jsonContent, '$.value'), '')) LIKE @searchTerm
                RETURN 1;

            RETURN 0;
        END;";

            await context.Database.ExecuteSqlRawAsync(startsWithScript);


            string endsWithScript = @"
        CREATE OR ALTER FUNCTION dbo.EndsWith (
            @jsonContent NVARCHAR(MAX),
            @searchTerm NVARCHAR(255)
        )
        RETURNS BIT
        AS
        BEGIN
            IF @searchTerm IS NULL
                RETURN 1;

            SET @searchTerm = '%' + LOWER(@searchTerm);

            IF LOWER(ISNULL(JSON_VALUE(@jsonContent, '$.value'), '')) LIKE @searchTerm
                RETURN 1;

            RETURN 0;
        END;";

            await context.Database.ExecuteSqlRawAsync(endsWithScript);


            string isEmptyScript = @"
        CREATE OR ALTER FUNCTION dbo.IsEmptyVal (
            @jsonContent NVARCHAR(MAX)
        )
        RETURNS BIT
        AS
        BEGIN
            IF LEN(ISNULL(JSON_VALUE(@jsonContent, '$.value'), '')) = 0
                RETURN 1;

            RETURN 0;
        END;";

            await context.Database.ExecuteSqlRawAsync(isEmptyScript);


            string isNotEmptyScript = @"
        CREATE OR ALTER FUNCTION dbo.IsNotEmptyVal (
            @jsonContent NVARCHAR(MAX)
        )
        RETURNS BIT
        AS
        BEGIN
            IF LEN(ISNULL(JSON_VALUE(@jsonContent, '$.value'), '')) > 0
                RETURN 1;

            RETURN 0;
        END;";

            await context.Database.ExecuteSqlRawAsync(isNotEmptyScript);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating SQL functions: {ex.Message}");
        }
    }
}
