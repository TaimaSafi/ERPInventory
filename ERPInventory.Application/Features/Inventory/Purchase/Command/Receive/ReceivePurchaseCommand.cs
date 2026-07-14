namespace ERPInventory.Application.Features.Inventory.Purchase.Command.Receive;

public static class ReceivePurchaseCommand
{
    public sealed class Request : ICommand<Response>
    {
        public string Reference { get; set; } = string.Empty;
        public DateTime ReceivedAt { get; set; }
        public Guid SupplierId { get; set; }
        public Guid WarehouseId { get; set; }
        public List<LineRequest> Lines { get; set; } = [];
    }

    public sealed class LineRequest
    {
        public Guid ProductId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
    }

    public sealed class Response
    {
        public Guid PurchaseId { get; set; }
        public string Reference { get; set; } = string.Empty;
        public List<BatchResponse> Batches { get; set; } = [];
        public sealed class BatchResponse
        {
            public Guid PurchaseLineId { get; set; }
            public Guid InventoryBatchId { get; set; }
            public string BatchNumber { get; set; } = string.Empty;
            public Guid ProductId { get; set; }
            public decimal OriginalQuantity { get; set; }
            public decimal RemainingQuantity { get; set; }
        }

    }
}
