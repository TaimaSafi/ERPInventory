namespace ERPInventory.Application.Features.Inventory.ProductCategory.Query.GetAll;

public static class GetAllProductCategoryQuery
{
    public sealed class Request : SearchRequest, IQuery<GetAllDataResponse<Response>> { }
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
