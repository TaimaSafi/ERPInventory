using FluentValidation;

namespace ERPInventory.Application.Features.Inventory.Supplier.Command.Add;

public sealed class AddSupplierValidator : AbstractValidator<AddSupplierCommand.Request>
{
    public AddSupplierValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage(ErrorMessages.SupplierRequiredFields)
            .MaximumLength(50).WithMessage(ErrorMessages.SupplierRequiredFields);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(ErrorMessages.SupplierRequiredFields)
            .MaximumLength(200).WithMessage(ErrorMessages.SupplierRequiredFields);

        RuleFor(x => x.PhoneNumber)
            .MaximumLength(30).WithMessage(ErrorMessages.SupplierRequiredFields);

        RuleFor(x => x.Email)
            .MaximumLength(320).WithMessage(ErrorMessages.SupplierRequiredFields)
            .EmailAddress().WithMessage(ErrorMessages.SupplierRequiredFields)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}
