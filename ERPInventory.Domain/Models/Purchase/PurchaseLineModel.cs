using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Product;

namespace ERPInventory.Domain.Models.Purchase;

public class PurchaseLineModel : BaseModel
{
    public Guid PurchaseId { get; set; }
    public PurchaseModel Purchase { get; set; } = null!;

    public Guid ProductId { get; set; }
    public ProductModel Product { get; set; } = null!;

    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }

    public InventoryBatchModel InventoryBatch { get; set; } = null!;
}
