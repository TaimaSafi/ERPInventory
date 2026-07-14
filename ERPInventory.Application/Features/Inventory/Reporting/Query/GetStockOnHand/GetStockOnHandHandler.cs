namespace ERPInventory.Application.Features.Inventory.Reporting.Query.GetStockOnHand;

public sealed class GetStockOnHandHandler(IAppDbContext context) : IQueryHandler<GetStockOnHandQuery.Request, GetAllDataResponse<GetStockOnHandQuery.Response>>
{
    public async Task<Result<GetAllDataResponse<GetStockOnHandQuery.Response>>> Handle(GetStockOnHandQuery.Request request, CancellationToken cancellationToken)
    {
        var query = context.InventoryBatches.AsNoTracking().AsQueryable();

        if (request.WarehouseId.HasValue)
            query = query.Where(x => x.WarehouseId == request.WarehouseId.Value);

        if (request.ProductId.HasValue)
            query = query.Where(x => x.ProductId == request.ProductId.Value);

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var search = request.Query.Trim();

            query = query.Where(x =>
                x.Product.Name.Contains(search) ||
                x.Product.Sku.Contains(search) ||
                x.Warehouse.Name.Contains(search) ||
                x.Warehouse.Code.Contains(search));
        }

        var data = query
            .GroupBy(x => new
            {
                x.ProductId,
                ProductName = x.Product.Name,
                ProductSku = x.Product.Sku,
                x.Product.LowStockThreshold,
                x.WarehouseId,
                WarehouseCode = x.Warehouse.Code,
                WarehouseName = x.Warehouse.Name,
                CreatedById = x.Product.CreatedById,
                CreatedByFirstName = x.Product.CreatedBy != null ? x.Product.CreatedBy.FirstName : string.Empty,
                CreatedByLastName = x.Product.CreatedBy != null ? x.Product.CreatedBy.LastName : string.Empty,
                x.Product.CreatedAt
            })
            .Select(x => new GetStockOnHandQuery.Response
            {
                ProductId = x.Key.ProductId,
                ProductName = x.Key.ProductName,
                Sku = x.Key.ProductSku,
                WarehouseId = x.Key.WarehouseId,
                WarehouseCode = x.Key.WarehouseCode,
                WarehouseName = x.Key.WarehouseName,
                OnHandQuantity = x.Sum(batch => batch.RemainingQuantity),
                LowStockThreshold = x.Key.LowStockThreshold,
                IsLowStock = x.Sum(batch => batch.RemainingQuantity) <= x.Key.LowStockThreshold,
                InventoryValue = x.Sum(batch => batch.RemainingQuantity * batch.UnitCost),
                LastReceivedAt = x.Max(batch => batch.ReceivedAt),
                CreatedById = x.Key.CreatedById,
                CreatedByName = x.Key.CreatedById.HasValue
                    ? x.Key.CreatedByFirstName + " " + x.Key.CreatedByLastName
                    : string.Empty,
                CreatedAt = x.Key.CreatedAt
            });

        if (request.OnlyLowStock)
            data = data.Where(x => x.IsLowStock);

        data = data
            .OrderByDescending(x => x.IsLowStock)
            .ThenBy(x => x.ProductName)
            .ThenBy(x => x.WarehouseName);

        return Result<GetAllDataResponse<GetStockOnHandQuery.Response>>.Success(
            await data.PaginateAsync(request));
    }
}
