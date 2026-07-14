namespace ERPInventory.Application.Features.Inventory.Sale.Command.Create;

public static class CreateSaleCommand
{
    public sealed class Request : ICommand<Response>
    {
        public string Reference { get; set; } = string.Empty;
        public DateTime SoldAt { get; set; }
        public Guid WarehouseId { get; set; }
        public List<LineRequest> Lines { get; set; } = [];
    }

    public sealed class LineRequest
    {
        public Guid ProductId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }

    public sealed class Response
    {
        public Guid SaleId { get; set; }
        public string Reference { get; set; } = string.Empty;
        public List<AllocationResponse> Allocations { get; set; } = [];

        public sealed class AllocationResponse
        {
            public Guid SaleLineId { get; set; }
            public Guid InventoryBatchId { get; set; }
            public string BatchNumber { get; set; } = string.Empty;
            public Guid ProductId { get; set; }
            public decimal Quantity { get; set; }
            public decimal UnitCost { get; set; }
        }
    }
}
