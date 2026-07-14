namespace ERPInventory.Application.Features.Inventory.Supplier.Command.Add;

public static class AddSupplierCommand
{
    public sealed class Request : ICommand
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
    }
}
