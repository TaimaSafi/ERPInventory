namespace ERPInventory.Application.Features.Inventory.Product.Command.Update;

public static class UpdateProductCommand
{
    public sealed class Request : ICommand
    {
        public Guid Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public Guid ProductCategoryId { get; set; }
        public decimal LowStockThreshold { get; set; }
    }
}
