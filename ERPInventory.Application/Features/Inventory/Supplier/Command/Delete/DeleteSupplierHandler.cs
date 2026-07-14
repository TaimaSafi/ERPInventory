namespace ERPInventory.Application.Features.Inventory.Supplier.Command.Delete;

public sealed class DeleteSupplierHandler(IAppDbContext context) : ICommandHandler<DeleteSupplierCommand.Request>
{
    public async Task<Result> Handle(DeleteSupplierCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var supplier = await context.Suppliers.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (supplier is null)
            result.ThrowException(ErrorMessages.SupplierNotFound, ResultStatus.NotFound);

        supplier!.IsValid = false;

        await context.SaveChangesAsync(cancellationToken);

        return result;
    }
}
