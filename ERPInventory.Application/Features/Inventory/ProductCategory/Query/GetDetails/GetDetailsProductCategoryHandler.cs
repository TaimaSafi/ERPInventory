namespace ERPInventory.Application.Features.Inventory.ProductCategory.Query.GetDetails;

public sealed class GetDetailsProductCategoryHandler(IAppDbContext context) : IQueryHandler<GetDetailsProductCategoryQuery.Request, GetDetailsProductCategoryQuery.Response>
{
    public async Task<Result<GetDetailsProductCategoryQuery.Response>> Handle(GetDetailsProductCategoryQuery.Request request, CancellationToken cancellationToken)
    {
        var result = new Result<GetDetailsProductCategoryQuery.Response>();

        result.Data = await context.ProductCategories.AsNoTracking().Where(x => x.Id == request.Id)
            .Select(x => new GetDetailsProductCategoryQuery.Response
            {
                Id = x.Id,
                Name = x.Name,
                ProductCount = x.Products.Count,
                CreatedById = x.CreatedById,
                CreatedByName = x.CreatedBy != null ? x.CreatedBy.FirstName + " " + x.CreatedBy.LastName : string.Empty,
                CreatedAt = x.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (result.Data is null)
            result.ThrowException(ErrorMessages.ProductCategoryNotFound, ResultStatus.NotFound);

        return result;
    }
}
