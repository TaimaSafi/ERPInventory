namespace ERPInventory.Application.Features.Inventory.Product.Query.GetDetails;


public sealed class GetDetailsProductHandler(IAppDbContext context) : IQueryHandler<GetDetailsProductQuery.Request, GetDetailsProductQuery.Response>
{
    public async Task<Result<GetDetailsProductQuery.Response>> Handle(GetDetailsProductQuery.Request request, CancellationToken cancellationToken)
    {
        var result = new Result<GetDetailsProductQuery.Response>();

        result.Data = await context.Products.AsNoTracking().Where(x => x.Id == request.Id)
            .Select(x => new GetDetailsProductQuery.Response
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
            }).FirstOrDefaultAsync(cancellationToken);

        if (result.Data is null)
            result.ThrowException(ErrorMessages.ProductNotFound, ResultStatus.NotFound);

        return result;
    }
}
