namespace ERPInventory.Application.Features.Inventory.Reporting.Query.GetStockOnHand;

public static class GetStockOnHandQuery
{
    public sealed class Request : SearchRequest, IQuery<GetAllDataResponse<Response>>
    {
        public Guid? WarehouseId { get; set; }
        public Guid? ProductId { get; set; }
        public bool OnlyLowStock { get; set; }
    }

    public sealed class Response
    {
        public Guid ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public Guid WarehouseId { get; set; }
        public string WarehouseCode { get; set; } = string.Empty;
        public string WarehouseName { get; set; } = string.Empty;
        public decimal OnHandQuantity { get; set; }
        public decimal LowStockThreshold { get; set; }
        public bool IsLowStock { get; set; }
        public decimal InventoryValue { get; set; }
        public DateTime? LastReceivedAt { get; set; }
        public Guid? CreatedById { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
