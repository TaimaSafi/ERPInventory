namespace ERPInventory.Application.Features.Inventory.ProductCategory.Command.Delete;

public sealed class DeleteProductCategoryHandler(IAppDbContext context) : ICommandHandler<DeleteProductCategoryCommand.Request>
{
    public async Task<Result> Handle(DeleteProductCategoryCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var category = await context.ProductCategories.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (category is null)
            result.ThrowException(ErrorMessages.ProductCategoryNotFound, ResultStatus.NotFound);

        if (await context.Products.AnyAsync(x => x.ProductCategoryId == request.Id, cancellationToken))
            result.ThrowException(ErrorMessages.ProductCategoryContainsActiveProducts, ResultStatus.ValidationError);

        category!.IsValid = false;

        await context.SaveChangesAsync(cancellationToken);

        return result;
    }
}
