namespace ERPInventory.Application.Features.Inventory.Supplier.Query.GetDetails;

public sealed class GetDetailsSupplierHandler(IAppDbContext context) : IQueryHandler<GetDetailsSupplierQuery.Request, GetDetailsSupplierQuery.Response>
{
    public async Task<Result<GetDetailsSupplierQuery.Response>> Handle(GetDetailsSupplierQuery.Request request, CancellationToken cancellationToken)
    {
        var result = new Result<GetDetailsSupplierQuery.Response>();

        result.Data = await context.Suppliers.AsNoTracking().Where(x => x.Id == request.Id)
            .Select(x => new GetDetailsSupplierQuery.Response
            {
                Id = x.Id,
                Code = x.Code,
                Name = x.Name,
                PhoneNumber = x.PhoneNumber,
                Email = x.Email,
                CreatedById = x.CreatedById,
                CreatedByName = x.CreatedBy != null ? x.CreatedBy.FirstName + " " + x.CreatedBy.LastName : string.Empty,
                CreatedAt = x.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (result.Data is null)
            result.ThrowException(ErrorMessages.SupplierNotFound, ResultStatus.NotFound);

        return result;
    }
}
