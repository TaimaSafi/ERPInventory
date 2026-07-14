using FluentValidation;

namespace ERPInventory.Application.Features.Inventory.Warehouse.Command.Update;

public sealed class UpdateWarehouseValidator : AbstractValidator<UpdateWarehouseCommand.Request>
{
    public UpdateWarehouseValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage(ErrorMessages.WarehouseRequiredFields);

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage(ErrorMessages.WarehouseRequiredFields)
            .MaximumLength(50).WithMessage(ErrorMessages.WarehouseRequiredFields);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(ErrorMessages.WarehouseRequiredFields)
            .MaximumLength(200).WithMessage(ErrorMessages.WarehouseRequiredFields);
    }
}
