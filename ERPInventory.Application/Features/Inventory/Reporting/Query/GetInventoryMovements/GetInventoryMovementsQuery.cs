namespace ERPInventory.Application.Features.Inventory.Reporting.Query.GetInventoryMovements;

public static class GetInventoryMovementsQuery
{
    public sealed class Request : PaginationRequest, IQuery<GetAllDataResponse<Response>>
    {
        public DateTime DateFrom { get; set; }
        public DateTime DateTo { get; set; }
        public Guid? WarehouseId { get; set; }
        public Guid? ProductId { get; set; }
        public Guid? SupplierId { get; set; }
        public Guid? ProductCategoryId { get; set; }
    }

    public sealed class Response
    {
        public DateTime OccurredAt { get; set; }
        public InventoryMovementType MovementType { get; set; }
        public string Reference { get; set; } = string.Empty;
        public Guid ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public Guid WarehouseId { get; set; }
        public string WarehouseCode { get; set; } = string.Empty;
        public string WarehouseName { get; set; } = string.Empty;
        public decimal QuantityIn { get; set; }
        public decimal QuantityOut { get; set; }
        public decimal Amount { get; set; }
        public decimal CostAmount { get; set; }
        public string CounterpartyName { get; set; } = string.Empty;
        public Guid? CreatedById { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
