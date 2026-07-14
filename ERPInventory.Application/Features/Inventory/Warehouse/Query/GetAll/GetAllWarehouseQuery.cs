namespace ERPInventory.Application.Features.Inventory.Warehouse.Query.GetAll;

public static class GetAllWarehouseQuery
{
    public sealed class Request : SearchRequest, IQuery<GetAllDataResponse<Response>> { }
    public sealed class Response
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public Guid? CreatedById { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
