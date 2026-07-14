using ERPInventory.Domain.Models.Product;

namespace ERPInventory.Application.Features.Inventory.Product.Command.Add;

public sealed class AddProductHandler(IAppDbContext context) : ICommandHandler<AddProductCommand.Request>
{
    public async Task<Result> Handle(AddProductCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var sku = request.Sku.Trim().ToUpperInvariant();

        if (!await context.ProductCategories.AnyAsync(x => x.Id == request.ProductCategoryId, cancellationToken))
            result.ThrowException(ErrorMessages.ProductCategoryNotFound, ResultStatus.NotFound);

        if (await context.Products.AnyAsync(x => x.Sku == sku, cancellationToken))
            result.ThrowException(ErrorMessages.ProductSkuAlreadyExists, ResultStatus.ValidationError);

        await context.Products.AddAsync(new ProductModel
        {
            Sku = sku,
            Name = request.Name.Trim(),
            ProductCategoryId = request.ProductCategoryId,
            LowStockThreshold = request.LowStockThreshold
        }, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return result;
    }
}
