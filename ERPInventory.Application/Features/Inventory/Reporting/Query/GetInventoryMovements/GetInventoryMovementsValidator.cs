using FluentValidation;

namespace ERPInventory.Application.Features.Inventory.Reporting.Query.GetInventoryMovements;

public sealed class GetInventoryMovementsValidator : AbstractValidator<GetInventoryMovementsQuery.Request>
{
    public GetInventoryMovementsValidator()
    {
        RuleFor(x => x.DateFrom)
            .NotEmpty()
            .WithMessage(ErrorMessages.ReportDateRangeRequired);

        RuleFor(x => x.DateTo)
            .NotEmpty()
            .WithMessage(ErrorMessages.ReportDateRangeRequired);

        RuleFor(x => x)
            .Must(x => x.DateTo >= x.DateFrom)
            .WithMessage(ErrorMessages.ReportDateRangeInvalid);
    }
}
