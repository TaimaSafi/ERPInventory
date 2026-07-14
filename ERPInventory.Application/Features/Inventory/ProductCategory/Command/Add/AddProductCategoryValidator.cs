using FluentValidation;

namespace ERPInventory.Application.Features.Inventory.ProductCategory.Command.Add;

public sealed class AddProductCategoryValidator : AbstractValidator<AddProductCategoryCommand.Request>
{
    public AddProductCategoryValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(ErrorMessages.ProductCategoryNameRequired)
            .MaximumLength(200).WithMessage(ErrorMessages.ProductCategoryNameRequired);
    }
}
