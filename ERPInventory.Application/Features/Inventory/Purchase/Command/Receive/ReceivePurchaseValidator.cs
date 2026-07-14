using FluentValidation;

namespace ERPInventory.Application.Features.Inventory.Purchase.Command.Receive;

public sealed class ReceivePurchaseValidator : AbstractValidator<ReceivePurchaseCommand.Request>
{
    public ReceivePurchaseValidator()
    {
        RuleFor(x => x.Reference)
            .NotEmpty().WithMessage(ErrorMessages.PurchaseRequiredFields)
            .MaximumLength(100).WithMessage(ErrorMessages.PurchaseRequiredFields);

        RuleFor(x => x.ReceivedAt)
            .NotEmpty().WithMessage(ErrorMessages.PurchaseRequiredFields);

        RuleFor(x => x.SupplierId)
            .NotEmpty().WithMessage(ErrorMessages.PurchaseRequiredFields);

        RuleFor(x => x.WarehouseId)
            .NotEmpty().WithMessage(ErrorMessages.PurchaseRequiredFields);

        RuleFor(x => x.Lines)
            .NotNull().WithMessage(ErrorMessages.PurchaseLinesRequired)
            .NotEmpty().WithMessage(ErrorMessages.PurchaseLinesRequired);

        RuleForEach(x => x.Lines)
            .ChildRules(line =>
            {
                line.RuleFor(x => x.ProductId)
                    .NotEmpty().WithMessage(ErrorMessages.PurchaseLineInvalid);

                line.RuleFor(x => x.Quantity)
                    .GreaterThan(0).WithMessage(ErrorMessages.PurchaseLineInvalid);

                line.RuleFor(x => x.UnitCost)
                    .GreaterThanOrEqualTo(0).WithMessage(ErrorMessages.PurchaseLineInvalid);
            });

        RuleFor(x => x.Lines)
            .Must(lines => lines is null || lines.Select(x => x.ProductId).Distinct().Count() == lines.Count)
            .WithMessage(ErrorMessages.PurchaseDuplicateProduct);
    }
}
