namespace ERPInventory.Application.Features.Inventory.Product.Command.Update;

public sealed class UpdateProductHandler(IAppDbContext context) : ICommandHandler<UpdateProductCommand.Request>
{
    public async Task<Result> Handle(UpdateProductCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var product = await context.Products.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (product is null)
            result.ThrowException(ErrorMessages.ProductNotFound, ResultStatus.NotFound);


        var sku = request.Sku.Trim().ToUpperInvariant();

        if (!await context.ProductCategories.AnyAsync(x => x.Id == request.ProductCategoryId, cancellationToken))
            result.ThrowException(ErrorMessages.ProductCategoryNotFound, ResultStatus.NotFound);

        if (await context.Products.AnyAsync(x => x.Sku == sku && x.Id != request.Id, cancellationToken))
            result.ThrowException(ErrorMessages.ProductSkuAlreadyExists, ResultStatus.ValidationError);

        product!.Sku = sku;
        product.Name = request.Name.Trim();
        product.ProductCategoryId = request.ProductCategoryId;
        product.LowStockThreshold = request.LowStockThreshold;

        await context.SaveChangesAsync(cancellationToken);
        return result;
    }
}
