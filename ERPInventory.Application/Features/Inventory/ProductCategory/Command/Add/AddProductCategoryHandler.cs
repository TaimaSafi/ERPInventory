using ERPInventory.Domain.Models.Product;

namespace ERPInventory.Application.Features.Inventory.ProductCategory.Command.Add;

public sealed class AddProductCategoryHandler(IAppDbContext context) : ICommandHandler<AddProductCategoryCommand.Request>
{
    public async Task<Result> Handle(AddProductCategoryCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var name = request.Name.Trim();

        if (await context.ProductCategories.AnyAsync(x => x.Name == name, cancellationToken))
            result.ThrowException(ErrorMessages.ProductCategoryNameAlreadyExists, ResultStatus.ValidationError);

        await context.ProductCategories.AddAsync(new ProductCategoryModel { Name = name }, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return result;
    }
}
