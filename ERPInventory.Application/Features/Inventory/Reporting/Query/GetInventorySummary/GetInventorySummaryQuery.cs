namespace ERPInventory.Application.Features.Inventory.Reporting.Query.GetInventorySummary;

public static class GetInventorySummaryQuery
{
    public sealed class Request : IQuery<Response>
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
        public int PurchaseCount { get; set; }
        public decimal PurchasedQuantity { get; set; }
        public decimal PurchaseValue { get; set; }
        public int SaleCount { get; set; }
        public decimal SoldQuantity { get; set; }
        public decimal SalesRevenue { get; set; }
        public decimal SalesCost { get; set; }
        public decimal GrossProfit { get; set; }
        public int TransferCount { get; set; }
        public decimal TransferredQuantity { get; set; }
        public decimal TransferredInQuantity { get; set; }
        public decimal TransferredOutQuantity { get; set; }
        public decimal CurrentInventoryQuantity { get; set; }
        public decimal CurrentInventoryValue { get; set; }
        public int LowStockItemCount { get; set; }
    }
}
