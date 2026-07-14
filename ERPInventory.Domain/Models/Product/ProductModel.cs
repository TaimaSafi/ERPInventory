using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Purchase;
using ERPInventory.Domain.Models.Sale;
using ERPInventory.Domain.Models.Stock;

namespace ERPInventory.Domain.Models.Product;

public class ProductModel : BaseModel
{
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal LowStockThreshold { get; set; }

    public Guid ProductCategoryId { get; set; }
    public ProductCategoryModel ProductCategory { get; set; } = null!;

    public ICollection<PurchaseLineModel> PurchaseLines { get; set; } = [];
    public ICollection<SaleLineModel> SaleLines { get; set; } = [];
    public ICollection<InventoryBatchModel> InventoryBatches { get; set; } = [];
    public ICollection<StockTransferLineModel> TransferLines { get; set; } = [];
}
