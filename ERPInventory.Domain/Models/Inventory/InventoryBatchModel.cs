using ERPInventory.Domain.Models.Product;
using ERPInventory.Domain.Models.Purchase;
using ERPInventory.Domain.Models.Sale;
using ERPInventory.Domain.Models.Stock;
using ERPInventory.Domain.Models.Supplier;

namespace ERPInventory.Domain.Models.Inventory;

public class InventoryBatchModel : BaseModel
{
    public string BatchNumber { get; set; } = string.Empty;
    public decimal OriginalQuantity { get; set; }
    public decimal RemainingQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public DateTime ReceivedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public Guid WarehouseId { get; set; }
    public WarehouseModel Warehouse { get; set; } = null!;

    public Guid ProductId { get; set; }
    public ProductModel Product { get; set; } = null!;

    public Guid SupplierId { get; set; }
    public SupplierModel Supplier { get; set; } = null!;

    public Guid? PurchaseLineId { get; set; }
    public PurchaseLineModel? PurchaseLine { get; set; }

    public ICollection<StockAllocationModel> SaleAllocations { get; set; } = [];
    public ICollection<StockTransferAllocationModel> OutgoingTransferAllocations { get; set; } = [];
    public ICollection<StockTransferAllocationModel> IncomingTransferAllocations { get; set; } = [];
}
