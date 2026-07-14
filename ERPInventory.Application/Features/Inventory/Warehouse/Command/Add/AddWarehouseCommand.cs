namespace ERPInventory.Application.Features.Inventory.Warehouse.Command.Add;

public static class AddWarehouseCommand
{
    public sealed class Request : ICommand
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}
