using ERPInventory.Domain.Models.Inventory;

namespace ERPInventory.Domain.Models.Sale;

public class StockAllocationModel : BaseModel
{
    public Guid SaleLineId { get; set; }
    public SaleLineModel SaleLine { get; set; } = null!;

    public Guid InventoryBatchId { get; set; }
    public InventoryBatchModel InventoryBatch { get; set; } = null!;

    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
}
