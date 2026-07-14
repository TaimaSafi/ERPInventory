using FluentValidation;

namespace ERPInventory.Application.Features.Inventory.Product.Command.Add;

public sealed class AddProductValidator : AbstractValidator<AddProductCommand.Request>
{
    public AddProductValidator()
    {
        RuleFor(x => x.Sku)
            .NotEmpty().WithMessage(ErrorMessages.ProductRequiredFields)
            .MaximumLength(100).WithMessage(ErrorMessages.ProductRequiredFields);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(ErrorMessages.ProductRequiredFields)
            .MaximumLength(250).WithMessage(ErrorMessages.ProductRequiredFields);

        RuleFor(x => x.ProductCategoryId)
            .NotEmpty().WithMessage(ErrorMessages.ProductRequiredFields);

        RuleFor(x => x.LowStockThreshold)
            .GreaterThanOrEqualTo(0).WithMessage(ErrorMessages.LowStockThresholdInvalid);
    }
}
