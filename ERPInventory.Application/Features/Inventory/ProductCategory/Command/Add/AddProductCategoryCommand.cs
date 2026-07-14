namespace ERPInventory.Application.Features.Inventory.ProductCategory.Command.Add;

public static class AddProductCategoryCommand
{
    public sealed class Request : ICommand
    {
        public string Name { get; set; } = string.Empty;
    }
}
