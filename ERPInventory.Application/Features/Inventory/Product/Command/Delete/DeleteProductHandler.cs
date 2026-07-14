namespace ERPInventory.Application.Features.Inventory.Product.Command.Delete;

public sealed class DeleteProductHandler(IAppDbContext context) : ICommandHandler<DeleteProductCommand.Request>
{
    public async Task<Result> Handle(DeleteProductCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var product = await context.Products.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (product is null)
            result.ThrowException(ErrorMessages.ProductNotFound, ResultStatus.NotFound);


        product!.IsValid = false;

        await context.SaveChangesAsync(cancellationToken);

        return result;
    }
}
