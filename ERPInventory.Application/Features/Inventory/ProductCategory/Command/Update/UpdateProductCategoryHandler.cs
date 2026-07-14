namespace ERPInventory.Application.Features.Inventory.ProductCategory.Command.Update;

public sealed class UpdateProductCategoryHandler(IAppDbContext context) : ICommandHandler<UpdateProductCategoryCommand.Request>
{
    public async Task<Result> Handle(UpdateProductCategoryCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var category = await context.ProductCategories.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (category is null)
            result.ThrowException(ErrorMessages.ProductCategoryNotFound, ResultStatus.NotFound);

        var name = request.Name.Trim();

        if (await context.ProductCategories.AnyAsync(x => x.Name == name && x.Id != request.Id, cancellationToken))
            result.ThrowException(ErrorMessages.ProductCategoryNameAlreadyExists, ResultStatus.ValidationError);

        category!.Name = name;

        await context.SaveChangesAsync(cancellationToken);

        return result;
    }
}
