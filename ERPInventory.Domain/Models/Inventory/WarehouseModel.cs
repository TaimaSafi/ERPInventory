using ERPInventory.Domain.Models.Purchase;
using ERPInventory.Domain.Models.Sale;
using ERPInventory.Domain.Models.Stock;

namespace ERPInventory.Domain.Models.Inventory;

public class WarehouseModel : BaseModel
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    public ICollection<InventoryBatchModel> InventoryBatches { get; set; } = [];
    public ICollection<PurchaseModel> Purchases { get; set; } = [];
    public ICollection<SaleModel> Sales { get; set; } = [];
    public ICollection<StockTransferModel> OutgoingTransfers { get; set; } = [];
    public ICollection<StockTransferModel> IncomingTransfers { get; set; } = [];
}
