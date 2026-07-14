using System.Linq.Dynamic.Core;

namespace ERPInventory.Application.Features.Inventory.ProductCategory.Query.GetAll;

public sealed class GetAllProductCategoryHandler(IAppDbContext context, IHttpContextAccessor httpContextAccessor, ParsingConfig parsingConfig)
    : BaseService(context, httpContextAccessor), IQueryHandler<GetAllProductCategoryQuery.Request, GetAllDataResponse<GetAllProductCategoryQuery.Response>>
{
    public async Task<Result<GetAllDataResponse<GetAllProductCategoryQuery.Response>>> Handle(GetAllProductCategoryQuery.Request request, CancellationToken cancellationToken)
    {
        var query = context.ProductCategories.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var search = request.Query.Trim();

            query = query.Where(x => x.Name.Contains(search));
        }

        var data = query.OrderBy(x => x.Name).Select(x => new GetAllProductCategoryQuery.Response
        {
            Id = x.Id,
            Name = x.Name,
            ProductCount = x.Products.Count,
            CreatedById = x.CreatedById,
            CreatedByName = x.CreatedBy != null ? x.CreatedBy.FirstName + " " + x.CreatedBy.LastName : string.Empty,
            CreatedAt = x.CreatedAt
        });

        return Result<GetAllDataResponse<GetAllProductCategoryQuery.Response>>.Success(await data.PaginateAsync(request));
    }
}
