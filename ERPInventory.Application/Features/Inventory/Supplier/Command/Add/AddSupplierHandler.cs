using ERPInventory.Domain.Models.Supplier;

namespace ERPInventory.Application.Features.Inventory.Supplier.Command.Add;

public sealed class AddSupplierHandler(IAppDbContext context) : ICommandHandler<AddSupplierCommand.Request>
{
    public async Task<Result> Handle(AddSupplierCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var code = request.Code.Trim().ToUpperInvariant();

        if (await context.Suppliers.AnyAsync(x => x.Code == code, cancellationToken))
            result.ThrowException(ErrorMessages.SupplierCodeAlreadyExists, ResultStatus.ValidationError);

        await context.Suppliers.AddAsync(new SupplierModel
        {
            Code = code,
            Name = request.Name.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            Email = request.Email?.Trim()
        }, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return result;
    }
}
