namespace ERPInventory.Application.Features.Inventory.ProductCategory.Command.Delete;

public static class DeleteProductCategoryCommand
{
    public sealed class Request : ICommand { public Guid Id { get; set; } }
}
