namespace ERPInventory.Application.Features.Inventory.Warehouse.Command.Delete;

public sealed class DeleteWarehouseHandler(IAppDbContext context) : ICommandHandler<DeleteWarehouseCommand.Request>
{
    public async Task<Result> Handle(DeleteWarehouseCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var warehouse = await context.Warehouses.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (warehouse is null)
            result.ThrowException(ErrorMessages.WarehouseNotFound, ResultStatus.NotFound);

        warehouse!.IsValid = false;

        await context.SaveChangesAsync(cancellationToken);

        return result;
    }
}
