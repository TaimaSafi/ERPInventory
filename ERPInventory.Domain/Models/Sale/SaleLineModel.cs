using ERPInventory.Domain.Models.Product;

namespace ERPInventory.Domain.Models.Sale;

public class SaleLineModel : BaseModel
{
    public Guid SaleId { get; set; }
    public SaleModel Sale { get; set; } = null!;

    public Guid ProductId { get; set; }
    public ProductModel Product { get; set; } = null!;

    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    public ICollection<StockAllocationModel> Allocations { get; set; } = [];
}
