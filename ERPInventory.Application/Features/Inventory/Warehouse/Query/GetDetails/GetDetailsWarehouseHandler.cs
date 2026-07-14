namespace ERPInventory.Application.Features.Inventory.Warehouse.Query.GetDetails;

public sealed class GetDetailsWarehouseHandler(IAppDbContext context) : IQueryHandler<GetDetailsWarehouseQuery.Request, GetDetailsWarehouseQuery.Response>
{
    public async Task<Result<GetDetailsWarehouseQuery.Response>> Handle(GetDetailsWarehouseQuery.Request request, CancellationToken cancellationToken)
    {
        var result = new Result<GetDetailsWarehouseQuery.Response>();

        result.Data = await context.Warehouses.AsNoTracking().Where(x => x.Id == request.Id)
            .Select(x => new GetDetailsWarehouseQuery.Response
            {
                Id = x.Id,
                Code = x.Code,
                Name = x.Name,
                CreatedById = x.CreatedById,
                CreatedByName = x.CreatedBy != null ? x.CreatedBy.FirstName + " " + x.CreatedBy.LastName : string.Empty,
                CreatedAt = x.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (result.Data is null)
            result.ThrowException(ErrorMessages.WarehouseNotFound, ResultStatus.NotFound);

        return result;
    }
}
