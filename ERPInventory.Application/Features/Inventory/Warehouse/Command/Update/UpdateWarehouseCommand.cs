namespace ERPInventory.Application.Features.Inventory.Warehouse.Command.Update;

public static class UpdateWarehouseCommand
{
    public sealed class Request : ICommand
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}
