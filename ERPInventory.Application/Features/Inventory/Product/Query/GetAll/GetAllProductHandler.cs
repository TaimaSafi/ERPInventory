using System.Linq.Dynamic.Core;

namespace ERPInventory.Application.Features.Inventory.Product.Query.GetAll;

public sealed class GetAllProductHandler(IAppDbContext context, IHttpContextAccessor httpContextAccessor, ParsingConfig parsingConfig)
    : BaseService(context, httpContextAccessor), IQueryHandler<GetAllProductQuery.Request, GetAllDataResponse<GetAllProductQuery.Response>>
{
    public async Task<Result<GetAllDataResponse<GetAllProductQuery.Response>>> Handle(GetAllProductQuery.Request request, CancellationToken cancellationToken)
    {
        var query = context.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var search = request.Query.Trim();

            query = query.Where(x =>
                x.Name.Contains(search) ||
                x.Sku.Contains(search) ||
                x.ProductCategory.Name.Contains(search));
        }

        var data = query.OrderBy(x => x.Name).Select(x => new GetAllProductQuery.Response
        {
            Id = x.Id,
            Sku = x.Sku,
            Name = x.Name,
            LowStockThreshold = x.LowStockThreshold,
            ProductCategoryId = x.ProductCategoryId,
            ProductCategoryName = x.ProductCategory.Name,
            CreatedById = x.CreatedById,
            CreatedByName = x.CreatedBy != null ? x.CreatedBy.FirstName + " " + x.CreatedBy.LastName : string.Empty,
            CreatedAt = x.CreatedAt
        });

        return Result<GetAllDataResponse<GetAllProductQuery.Response>>.Success(await data.PaginateAsync(request));
    }
}
