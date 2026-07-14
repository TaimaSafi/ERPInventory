namespace ERPInventory.Application.Features.Inventory.ProductCategory.Query.GetDetails;

public static class GetDetailsProductCategoryQuery
{
    public sealed class Request : IQuery<Response> { public Guid Id { get; set; } }
    public sealed class Response
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int ProductCount { get; set; }
        public Guid? CreatedById { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
