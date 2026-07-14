using FluentValidation;

namespace ERPInventory.Application.Features.Inventory.Reporting.Query.GetInventorySummary;

public sealed class GetInventorySummaryValidator : AbstractValidator<GetInventorySummaryQuery.Request>
{
    public GetInventorySummaryValidator()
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
