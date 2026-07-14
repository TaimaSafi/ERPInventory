using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Product;
using ERPInventory.Domain.Models.Purchase;
using ERPInventory.Domain.Models.Sale;
using ERPInventory.Domain.Models.Stock;
using ERPInventory.Domain.Models.Supplier;
using ERPInventory.Domain.Models.User;

namespace ERPInventory.Application.Abstraction.Persistence;

public interface IAppDbContext
{
    DbSet<UserModel> User { get; }
    DbSet<SessionModel> Session { get; }
    DbSet<WarehouseModel> Warehouses { get; }
    DbSet<SupplierModel> Suppliers { get; }
    DbSet<ProductCategoryModel> ProductCategories { get; }
    DbSet<ProductModel> Products { get; }
    DbSet<PurchaseModel> Purchases { get; }
    DbSet<PurchaseLineModel> PurchaseLines { get; }
    DbSet<InventoryBatchModel> InventoryBatches { get; }
    DbSet<SaleModel> Sales { get; }
    DbSet<SaleLineModel> SaleLines { get; }
    DbSet<StockAllocationModel> StockAllocations { get; }
    DbSet<StockTransferModel> StockTransfers { get; }
    DbSet<StockTransferLineModel> StockTransferLines { get; }
    DbSet<StockTransferAllocationModel> StockTransferAllocations { get; }

    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
