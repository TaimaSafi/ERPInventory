namespace ERPInventory.Application.Features.Inventory.StockTransfer.Command.Create;

public static class CreateStockTransferCommand
{
    public sealed class Request : ICommand<Response>
    {
        public string Reference { get; set; } = string.Empty;
        public string IdempotencyKey { get; set; } = string.Empty;
        public Guid SourceWarehouseId { get; set; }
        public Guid DestinationWarehouseId { get; set; }
        public List<LineRequest> Lines { get; set; } = [];
    }

    public sealed class LineRequest
    {
        public Guid ProductId { get; set; }
        public decimal Quantity { get; set; }
    }

    public sealed class Response
    {
        public Guid StockTransferId { get; set; }
        public string Reference { get; set; } = string.Empty;
        public StockTransferStatus Status { get; set; }
        public DateTime? CompletedAt { get; set; }
        public List<AllocationResponse> Allocations { get; set; } = [];

        public sealed class AllocationResponse
        {
            public Guid StockTransferLineId { get; set; }
            public Guid ProductId { get; set; }
            public Guid SourceInventoryBatchId { get; set; }
            public string SourceBatchNumber { get; set; } = string.Empty;
            public Guid DestinationInventoryBatchId { get; set; }
            public string DestinationBatchNumber { get; set; } = string.Empty;
            public decimal Quantity { get; set; }
            public decimal UnitCost { get; set; }
        }
    }
}
