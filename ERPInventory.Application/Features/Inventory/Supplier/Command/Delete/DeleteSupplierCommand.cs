namespace ERPInventory.Application.Features.Inventory.Supplier.Command.Delete;

public static class DeleteSupplierCommand
{
    public sealed class Request : ICommand { public Guid Id { get; set; } }
}
