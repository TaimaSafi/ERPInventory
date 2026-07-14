using FluentValidation;

namespace ERPInventory.Application.Features.Inventory.StockTransfer.Command.Create;

public sealed class CreateStockTransferValidator : AbstractValidator<CreateStockTransferCommand.Request>
{
    public CreateStockTransferValidator()
    {
        RuleFor(x => x.Reference)
            .NotEmpty()
            .WithMessage(ErrorMessages.StockTransferRequiredFields)
            .MaximumLength(100)
            .WithMessage(ErrorMessages.StockTransferRequiredFields);

        RuleFor(x => x.IdempotencyKey)
            .NotEmpty()
            .WithMessage(ErrorMessages.StockTransferRequiredFields)
            .MaximumLength(200)
            .WithMessage(ErrorMessages.StockTransferRequiredFields);

        RuleFor(x => x.SourceWarehouseId)
            .NotEmpty()
            .WithMessage(ErrorMessages.StockTransferRequiredFields);

        RuleFor(x => x.DestinationWarehouseId)
            .NotEmpty()
            .WithMessage(ErrorMessages.StockTransferRequiredFields);

        RuleFor(x => x.Lines)
            .NotNull()
            .WithMessage(ErrorMessages.StockTransferLinesRequired)
            .NotEmpty()
            .WithMessage(ErrorMessages.StockTransferLinesRequired);

        RuleForEach(x => x.Lines)
            .ChildRules(line =>
            {
                line.RuleFor(x => x.ProductId)
                    .NotEmpty()
                    .WithMessage(ErrorMessages.StockTransferLineInvalid);

                line.RuleFor(x => x.Quantity)
                    .GreaterThan(0)
                    .WithMessage(ErrorMessages.StockTransferLineInvalid);
            });

        RuleFor(x => x.Lines)
            .Must(lines => lines is null || lines.Select(x => x.ProductId).Distinct().Count() == lines.Count)
            .WithMessage(ErrorMessages.StockTransferDuplicateProduct);
    }
}
