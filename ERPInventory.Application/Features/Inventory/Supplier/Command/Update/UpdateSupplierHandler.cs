namespace ERPInventory.Application.Features.Inventory.Supplier.Command.Update;

public sealed class UpdateSupplierHandler(IAppDbContext context) : ICommandHandler<UpdateSupplierCommand.Request>
{
    public async Task<Result> Handle(UpdateSupplierCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var supplier = await context.Suppliers.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (supplier is null)
            result.ThrowException(ErrorMessages.SupplierNotFound, ResultStatus.NotFound);

        var code = request.Code.Trim().ToUpperInvariant();

        if (await context.Suppliers.AnyAsync(x => x.Code == code && x.Id != request.Id, cancellationToken))
            result.ThrowException(ErrorMessages.SupplierCodeAlreadyExists, ResultStatus.ValidationError);

        supplier!.Code = code;
        supplier.Name = request.Name.Trim();
        supplier.PhoneNumber = request.PhoneNumber?.Trim();
        supplier.Email = request.Email?.Trim();

        await context.SaveChangesAsync(cancellationToken);

        return result;
    }
}
