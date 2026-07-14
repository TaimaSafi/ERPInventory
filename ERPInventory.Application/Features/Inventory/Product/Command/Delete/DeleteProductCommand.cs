namespace ERPInventory.Application.Features.Inventory.Product.Command.Delete;

public static class DeleteProductCommand
{
    public sealed class Request : ICommand { public Guid Id { get; set; } }
}
