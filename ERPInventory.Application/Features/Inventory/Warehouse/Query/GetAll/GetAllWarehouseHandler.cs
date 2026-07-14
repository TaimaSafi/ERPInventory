using System.Linq.Dynamic.Core;

namespace ERPInventory.Application.Features.Inventory.Warehouse.Query.GetAll;

public sealed class GetAllWarehouseHandler(IAppDbContext context, IHttpContextAccessor httpContextAccessor, ParsingConfig parsingConfig)
    : BaseService(context, httpContextAccessor), IQueryHandler<GetAllWarehouseQuery.Request, GetAllDataResponse<GetAllWarehouseQuery.Response>>
{
    public async Task<Result<GetAllDataResponse<GetAllWarehouseQuery.Response>>> Handle(GetAllWarehouseQuery.Request request, CancellationToken cancellationToken)
    {
        var query = context.Warehouses.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var search = request.Query.Trim();

            query = query.Where(x =>
                x.Name.Contains(search) ||
                x.Code.Contains(search));
        }

        var data = query.OrderBy(x => x.Name).Select(x => new GetAllWarehouseQuery.Response
        {
            Id = x.Id,
            Code = x.Code,
            Name = x.Name,
            CreatedById = x.CreatedById,
            CreatedByName = x.CreatedBy != null ? x.CreatedBy.FirstName + " " + x.CreatedBy.LastName : string.Empty,
            CreatedAt = x.CreatedAt
        });

        return Result<GetAllDataResponse<GetAllWarehouseQuery.Response>>.Success(await data.PaginateAsync(request));
    }
}
