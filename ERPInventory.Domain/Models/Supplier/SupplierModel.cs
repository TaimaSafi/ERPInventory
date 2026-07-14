using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Purchase;

namespace ERPInventory.Domain.Models.Supplier;

public class SupplierModel : BaseModel
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }

    public ICollection<PurchaseModel> Purchases { get; set; } = [];
    public ICollection<InventoryBatchModel> InventoryBatches { get; set; } = [];
}
