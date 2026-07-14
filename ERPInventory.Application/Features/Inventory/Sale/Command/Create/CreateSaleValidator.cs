using FluentValidation;

namespace ERPInventory.Application.Features.Inventory.Sale.Command.Create;

public sealed class CreateSaleValidator : AbstractValidator<CreateSaleCommand.Request>
{
    public CreateSaleValidator()
    {
        RuleFor(x => x.Reference)
            .NotEmpty().WithMessage(ErrorMessages.SaleRequiredFields)
            .MaximumLength(100).WithMessage(ErrorMessages.SaleRequiredFields);

        RuleFor(x => x.SoldAt)
            .NotEmpty().WithMessage(ErrorMessages.SaleRequiredFields);

        RuleFor(x => x.WarehouseId)
            .NotEmpty().WithMessage(ErrorMessages.SaleRequiredFields);

        RuleFor(x => x.Lines)
            .NotNull().WithMessage(ErrorMessages.SaleLinesRequired)
            .NotEmpty().WithMessage(ErrorMessages.SaleLinesRequired);

        RuleForEach(x => x.Lines)
            .ChildRules(line =>
            {
                line.RuleFor(x => x.ProductId)
                    .NotEmpty().WithMessage(ErrorMessages.SaleLineInvalid);

                line.RuleFor(x => x.Quantity)
                    .GreaterThan(0).WithMessage(ErrorMessages.SaleLineInvalid);

                line.RuleFor(x => x.UnitPrice)
                    .GreaterThanOrEqualTo(0).WithMessage(ErrorMessages.SaleLineInvalid);
            });

        RuleFor(x => x.Lines)
            .Must(lines => lines is null || lines.Select(x => x.ProductId).Distinct().Count() == lines.Count)
            .WithMessage(ErrorMessages.SaleDuplicateProduct);
    }
}
