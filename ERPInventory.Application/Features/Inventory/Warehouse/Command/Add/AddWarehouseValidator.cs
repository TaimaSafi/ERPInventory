using FluentValidation;

namespace ERPInventory.Application.Features.Inventory.Warehouse.Command.Add;

public sealed class AddWarehouseValidator : AbstractValidator<AddWarehouseCommand.Request>
{
    public AddWarehouseValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage(ErrorMessages.WarehouseRequiredFields)
            .MaximumLength(50).WithMessage(ErrorMessages.WarehouseRequiredFields);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(ErrorMessages.WarehouseRequiredFields)
            .MaximumLength(200).WithMessage(ErrorMessages.WarehouseRequiredFields);
    }
}
