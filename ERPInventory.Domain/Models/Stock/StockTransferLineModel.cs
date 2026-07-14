using ERPInventory.Domain.Models.Product;

namespace ERPInventory.Domain.Models.Stock;

public class StockTransferLineModel : BaseModel
{
    public Guid StockTransferId { get; set; }
    public StockTransferModel StockTransfer { get; set; } = null!;

    public Guid ProductId { get; set; }
    public ProductModel Product { get; set; } = null!;

    public decimal Quantity { get; set; }
    public ICollection<StockTransferAllocationModel> Allocations { get; set; } = [];
}
