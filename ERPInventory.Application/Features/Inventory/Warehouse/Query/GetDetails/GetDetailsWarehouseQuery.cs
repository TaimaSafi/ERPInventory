namespace ERPInventory.Application.Features.Inventory.Warehouse.Query.GetDetails;

public static class GetDetailsWarehouseQuery
{
    public sealed class Request : IQuery<Response> { public Guid Id { get; set; } }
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
