namespace ERPInventory.Application.Features.Inventory.Reporting.Query.GetInventoryMovements;

public sealed class GetInventoryMovementsHandler(IAppDbContext context)
    : IQueryHandler<GetInventoryMovementsQuery.Request, GetAllDataResponse<GetInventoryMovementsQuery.Response>>
{
    public async Task<Result<GetAllDataResponse<GetInventoryMovementsQuery.Response>>> Handle(
        GetInventoryMovementsQuery.Request request,
        CancellationToken cancellationToken)
    {
        var dateToExclusive = request.DateTo.Date.AddDays(1);

        var purchaseMovements = await context.PurchaseLines
            .AsNoTracking()
            .Where(x => x.Purchase.ReceivedAt >= request.DateFrom && x.Purchase.ReceivedAt < dateToExclusive)
            .Where(x => !request.WarehouseId.HasValue || x.Purchase.WarehouseId == request.WarehouseId.Value)
            .Where(x => !request.ProductId.HasValue || x.ProductId == request.ProductId.Value)
            .Where(x => !request.SupplierId.HasValue || x.Purchase.SupplierId == request.SupplierId.Value)
            .Where(x => !request.ProductCategoryId.HasValue || x.Product.ProductCategoryId == request.ProductCategoryId.Value)
            .Select(x => new GetInventoryMovementsQuery.Response
            {
                OccurredAt = x.Purchase.ReceivedAt,
                MovementType = InventoryMovementType.PurchaseReceipt,
                Reference = x.Purchase.Reference,
                ProductId = x.ProductId,
                ProductName = x.Product.Name,
                Sku = x.Product.Sku,
                WarehouseId = x.Purchase.WarehouseId,
                WarehouseCode = x.Purchase.Warehouse.Code,
                WarehouseName = x.Purchase.Warehouse.Name,
                QuantityIn = x.Quantity,
                QuantityOut = 0,
                Amount = x.Quantity * x.UnitCost,
                CostAmount = x.Quantity * x.UnitCost,
                CounterpartyName = x.Purchase.Supplier.Name,
                CreatedById = x.Purchase.CreatedById,
                CreatedByName = x.Purchase.CreatedBy != null
                    ? x.Purchase.CreatedBy.FirstName + " " + x.Purchase.CreatedBy.LastName
                    : string.Empty,
                CreatedAt = x.Purchase.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var saleMovements = await context.SaleLines
            .AsNoTracking()
            .Where(x => x.Sale.SoldAt >= request.DateFrom && x.Sale.SoldAt < dateToExclusive)
            .Where(x => !request.WarehouseId.HasValue || x.Sale.WarehouseId == request.WarehouseId.Value)
            .Where(x => !request.ProductId.HasValue || x.ProductId == request.ProductId.Value)
            .Where(x => !request.SupplierId.HasValue || x.Allocations.Any(allocation => allocation.InventoryBatch.SupplierId == request.SupplierId.Value))
            .Where(x => !request.ProductCategoryId.HasValue || x.Product.ProductCategoryId == request.ProductCategoryId.Value)
            .Select(x => new GetInventoryMovementsQuery.Response
            {
                OccurredAt = x.Sale.SoldAt,
                MovementType = InventoryMovementType.Sale,
                Reference = x.Sale.Reference,
                ProductId = x.ProductId,
                ProductName = x.Product.Name,
                Sku = x.Product.Sku,
                WarehouseId = x.Sale.WarehouseId,
                WarehouseCode = x.Sale.Warehouse.Code,
                WarehouseName = x.Sale.Warehouse.Name,
                QuantityIn = 0,
                QuantityOut = x.Quantity,
                Amount = x.Quantity * x.UnitPrice,
                CostAmount = x.Allocations.Sum(allocation => allocation.Quantity * allocation.UnitCost),
                CounterpartyName = string.Empty,
                CreatedById = x.Sale.CreatedById,
                CreatedByName = x.Sale.CreatedBy != null
                    ? x.Sale.CreatedBy.FirstName + " " + x.Sale.CreatedBy.LastName
                    : string.Empty,
                CreatedAt = x.Sale.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var transferOutMovements = await context.StockTransferLines
            .AsNoTracking()
            .Where(x => x.StockTransfer.CompletedAt >= request.DateFrom && x.StockTransfer.CompletedAt < dateToExclusive)
            .Where(x => x.StockTransfer.Status == StockTransferStatus.Completed)
            .Where(x => !request.WarehouseId.HasValue || x.StockTransfer.SourceWarehouseId == request.WarehouseId.Value)
            .Where(x => !request.ProductId.HasValue || x.ProductId == request.ProductId.Value)
            .Where(x => !request.SupplierId.HasValue || x.Allocations.Any(allocation => allocation.SourceInventoryBatch.SupplierId == request.SupplierId.Value))
            .Where(x => !request.ProductCategoryId.HasValue || x.Product.ProductCategoryId == request.ProductCategoryId.Value)
            .Select(x => new GetInventoryMovementsQuery.Response
            {
                OccurredAt = x.StockTransfer.CompletedAt!.Value,
                MovementType = InventoryMovementType.TransferOut,
                Reference = x.StockTransfer.Reference,
                ProductId = x.ProductId,
                ProductName = x.Product.Name,
                Sku = x.Product.Sku,
                WarehouseId = x.StockTransfer.SourceWarehouseId,
                WarehouseCode = x.StockTransfer.SourceWarehouse.Code,
                WarehouseName = x.StockTransfer.SourceWarehouse.Name,
                QuantityIn = 0,
                QuantityOut = x.Quantity,
                Amount = x.Allocations.Sum(allocation => allocation.Quantity * allocation.SourceInventoryBatch.UnitCost),
                CostAmount = x.Allocations.Sum(allocation => allocation.Quantity * allocation.SourceInventoryBatch.UnitCost),
                CounterpartyName = x.StockTransfer.DestinationWarehouse.Name,
                CreatedById = x.StockTransfer.CreatedById,
                CreatedByName = x.StockTransfer.CreatedBy != null
                    ? x.StockTransfer.CreatedBy.FirstName + " " + x.StockTransfer.CreatedBy.LastName
                    : string.Empty,
                CreatedAt = x.StockTransfer.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var transferInMovements = await context.StockTransferLines
            .AsNoTracking()
            .Where(x => x.StockTransfer.CompletedAt >= request.DateFrom && x.StockTransfer.CompletedAt < dateToExclusive)
            .Where(x => x.StockTransfer.Status == StockTransferStatus.Completed)
            .Where(x => !request.WarehouseId.HasValue || x.StockTransfer.DestinationWarehouseId == request.WarehouseId.Value)
            .Where(x => !request.ProductId.HasValue || x.ProductId == request.ProductId.Value)
            .Where(x => !request.SupplierId.HasValue || x.Allocations.Any(allocation => allocation.SourceInventoryBatch.SupplierId == request.SupplierId.Value))
            .Where(x => !request.ProductCategoryId.HasValue || x.Product.ProductCategoryId == request.ProductCategoryId.Value)
            .Select(x => new GetInventoryMovementsQuery.Response
            {
                OccurredAt = x.StockTransfer.CompletedAt!.Value,
                MovementType = InventoryMovementType.TransferIn,
                Reference = x.StockTransfer.Reference,
                ProductId = x.ProductId,
                ProductName = x.Product.Name,
                Sku = x.Product.Sku,
                WarehouseId = x.StockTransfer.DestinationWarehouseId,
                WarehouseCode = x.StockTransfer.DestinationWarehouse.Code,
                WarehouseName = x.StockTransfer.DestinationWarehouse.Name,
                QuantityIn = x.Quantity,
                QuantityOut = 0,
                Amount = x.Allocations.Sum(allocation => allocation.Quantity * allocation.SourceInventoryBatch.UnitCost),
                CostAmount = x.Allocations.Sum(allocation => allocation.Quantity * allocation.SourceInventoryBatch.UnitCost),
                CounterpartyName = x.StockTransfer.SourceWarehouse.Name,
                CreatedById = x.StockTransfer.CreatedById,
                CreatedByName = x.StockTransfer.CreatedBy != null
                    ? x.StockTransfer.CreatedBy.FirstName + " " + x.StockTransfer.CreatedBy.LastName
                    : string.Empty,
                CreatedAt = x.StockTransfer.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var data = purchaseMovements
            .Concat(saleMovements)
            .Concat(transferOutMovements)
            .Concat(transferInMovements)
            .OrderByDescending(x => x.OccurredAt)
            .ThenBy(x => x.Reference)
            .ThenBy(x => GetMovementTypeOrder(x.MovementType));

        return Result<GetAllDataResponse<GetInventoryMovementsQuery.Response>>.Success(data.Paginate(request));
    }

    private static int GetMovementTypeOrder(InventoryMovementType movementType) =>
        movementType switch
        {
            InventoryMovementType.TransferIn => 0,
            InventoryMovementType.TransferOut => 1,
            InventoryMovementType.Sale => 2,
            InventoryMovementType.PurchaseReceipt => 3,
            InventoryMovementType.Adjustment => 4,
            InventoryMovementType.Return => 5,
            _ => 6
        };
}
