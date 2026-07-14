namespace ERPInventory.Domain.Models.Product;

public class ProductCategoryModel : BaseModel
{
    public string Name { get; set; } = string.Empty;
    public ICollection<ProductModel> Products { get; set; } = [];
}
