using FluentValidation;

namespace ERPInventory.Application.Features.Inventory.Supplier.Command.Update;

public sealed class UpdateSupplierValidator : AbstractValidator<UpdateSupplierCommand.Request>
{
    public UpdateSupplierValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage(ErrorMessages.SupplierRequiredFields);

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
