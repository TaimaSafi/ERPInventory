using ERPInventory.Domain.Models.Inventory;

namespace ERPInventory.Application.Features.Inventory.Warehouse.Command.Add;

public sealed class AddWarehouseHandler(IAppDbContext context) : ICommandHandler<AddWarehouseCommand.Request>
{
    public async Task<Result> Handle(AddWarehouseCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var code = request.Code.Trim().ToUpperInvariant();

        if (await context.Warehouses.AnyAsync(x => x.Code == code, cancellationToken))
            result.ThrowException(ErrorMessages.WarehouseCodeAlreadyExists, ResultStatus.ValidationError);

        await context.Warehouses.AddAsync(new WarehouseModel { Code = code, Name = request.Name.Trim() }, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return result;
    }
}
