namespace ERPInventory.Application.Features.Inventory.Warehouse.Command.Update;

public sealed class UpdateWarehouseHandler(IAppDbContext context) : ICommandHandler<UpdateWarehouseCommand.Request>
{
    public async Task<Result> Handle(UpdateWarehouseCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var warehouse = await context.Warehouses.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (warehouse is null)
            result.ThrowException(ErrorMessages.WarehouseNotFound, ResultStatus.NotFound);

        var code = request.Code.Trim().ToUpperInvariant();

        if (await context.Warehouses.AnyAsync(x => x.Code == code && x.Id != request.Id, cancellationToken))
            result.ThrowException(ErrorMessages.WarehouseCodeAlreadyExists, ResultStatus.ValidationError);

        warehouse!.Code = code;
        warehouse.Name = request.Name.Trim();

        await context.SaveChangesAsync(cancellationToken);

        return result;
    }
}
