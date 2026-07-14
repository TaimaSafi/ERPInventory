namespace ERPInventory.Application.Features.Inventory.Product.Query.GetDetails;

public static class GetDetailsProductQuery
{
    public sealed class Request : IQuery<Response> { public Guid Id { get; set; } }
    public sealed class Response
    {
        public Guid Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal LowStockThreshold { get; set; }
        public Guid ProductCategoryId { get; set; }
        public string ProductCategoryName { get; set; } = string.Empty;
        public Guid? CreatedById { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
