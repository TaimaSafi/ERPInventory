namespace ERPInventory.Application.Features.Inventory.Warehouse.Command.Delete;

public static class DeleteWarehouseCommand
{
    public sealed class Request : ICommand { public Guid Id { get; set; } }
}
