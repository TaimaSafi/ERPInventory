namespace ERPInventory.Application.Features.Inventory.Supplier.Query.GetDetails;

public static class GetDetailsSupplierQuery
{
    public sealed class Request : IQuery<Response> { public Guid Id { get; set; } }
    public sealed class Response
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public Guid? CreatedById { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
