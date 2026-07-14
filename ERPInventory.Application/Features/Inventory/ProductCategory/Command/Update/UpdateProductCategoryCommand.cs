namespace ERPInventory.Application.Features.Inventory.ProductCategory.Command.Update;

public static class UpdateProductCategoryCommand
{
    public sealed class Request : ICommand
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
