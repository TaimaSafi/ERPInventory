using ERPInventory.Domain.Models.Inventory;

namespace ERPInventory.Domain.Models.Sale;

public class SaleModel : BaseModel
{
    public string Reference { get; set; } = string.Empty;
    public DateTime SoldAt { get; set; }

    public Guid WarehouseId { get; set; }
    public WarehouseModel Warehouse { get; set; } = null!;

    public ICollection<SaleLineModel> Lines { get; set; } = [];
}
