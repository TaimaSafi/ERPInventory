using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Supplier;

namespace ERPInventory.Domain.Models.Purchase;

public class PurchaseModel : BaseModel
{
    public string Reference { get; set; } = string.Empty;
    public DateTime ReceivedAt { get; set; }

    public Guid SupplierId { get; set; }
    public SupplierModel Supplier { get; set; } = null!;

    public Guid WarehouseId { get; set; }
    public WarehouseModel Warehouse { get; set; } = null!;

    public ICollection<PurchaseLineModel> Lines { get; set; } = [];
}
