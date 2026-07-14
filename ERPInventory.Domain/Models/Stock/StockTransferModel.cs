using ERPInventory.Domain.Models.Inventory;

namespace ERPInventory.Domain.Models.Stock;


public class StockTransferModel : BaseModel
{
    public string Reference { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public StockTransferStatus Status { get; set; } = StockTransferStatus.Pending;
    public DateTime? CompletedAt { get; set; }

    public Guid SourceWarehouseId { get; set; }
    public WarehouseModel SourceWarehouse { get; set; } = null!;

    public Guid DestinationWarehouseId { get; set; }
    public WarehouseModel DestinationWarehouse { get; set; } = null!;

    public ICollection<StockTransferLineModel> Lines { get; set; } = [];
}
