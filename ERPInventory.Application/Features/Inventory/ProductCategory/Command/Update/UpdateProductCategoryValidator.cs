using FluentValidation;

namespace ERPInventory.Application.Features.Inventory.ProductCategory.Command.Update;

public sealed class UpdateProductCategoryValidator : AbstractValidator<UpdateProductCategoryCommand.Request>
{
    public UpdateProductCategoryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage(ErrorMessages.ProductCategoryNameRequired);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(ErrorMessages.ProductCategoryNameRequired)
            .MaximumLength(200).WithMessage(ErrorMessages.ProductCategoryNameRequired);
    }
}
