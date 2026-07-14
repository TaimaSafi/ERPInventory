using ERPInventory.Domain.Models.Inventory;

namespace ERPInventory.Domain.Models.Stock;

public class StockTransferAllocationModel : BaseModel
{
    public Guid StockTransferLineId { get; set; }
    public StockTransferLineModel StockTransferLine { get; set; } = null!;

    public Guid SourceInventoryBatchId { get; set; }
    public InventoryBatchModel SourceInventoryBatch { get; set; } = null!;

    public Guid DestinationInventoryBatchId { get; set; }
    public InventoryBatchModel DestinationInventoryBatch { get; set; } = null!;

    public decimal Quantity { get; set; }
}