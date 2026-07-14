namespace ERPInventory.Application.Features.Inventory.Reporting.Query.GetInventorySummary;

public sealed class GetInventorySummaryHandler(IAppDbContext context)
    : IQueryHandler<GetInventorySummaryQuery.Request, GetInventorySummaryQuery.Response>
{
    public async Task<Result<GetInventorySummaryQuery.Response>> Handle(
        GetInventorySummaryQuery.Request request,
        CancellationToken cancellationToken)
    {
        var dateToExclusive = request.DateTo.Date.AddDays(1);

        var purchaseLines = context.PurchaseLines
            .AsNoTracking()
            .Where(x => x.Purchase.ReceivedAt >= request.DateFrom && x.Purchase.ReceivedAt < dateToExclusive)
            .Where(x => !request.WarehouseId.HasValue || x.Purchase.WarehouseId == request.WarehouseId.Value)
            .Where(x => !request.ProductId.HasValue || x.ProductId == request.ProductId.Value)
            .Where(x => !request.SupplierId.HasValue || x.Purchase.SupplierId == request.SupplierId.Value)
            .Where(x => !request.ProductCategoryId.HasValue || x.Product.ProductCategoryId == request.ProductCategoryId.Value);

        var purchaseSummary = await purchaseLines
            .GroupBy(_ => 1)
            .Select(x => new
            {
                PurchaseCount = x.Select(line => line.PurchaseId).Distinct().Count(),
                PurchasedQuantity = x.Sum(line => line.Quantity),
                PurchaseValue = x.Sum(line => line.Quantity * line.UnitCost)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var saleAllocations = context.StockAllocations
            .AsNoTracking()
            .Where(x => x.SaleLine.Sale.SoldAt >= request.DateFrom && x.SaleLine.Sale.SoldAt < dateToExclusive)
            .Where(x => !request.WarehouseId.HasValue || x.SaleLine.Sale.WarehouseId == request.WarehouseId.Value)
            .Where(x => !request.ProductId.HasValue || x.SaleLine.ProductId == request.ProductId.Value)
            .Where(x => !request.SupplierId.HasValue || x.InventoryBatch.SupplierId == request.SupplierId.Value)
            .Where(x => !request.ProductCategoryId.HasValue || x.SaleLine.Product.ProductCategoryId == request.ProductCategoryId.Value);

        var saleSummary = await saleAllocations
            .GroupBy(_ => 1)
            .Select(x => new
            {
                SaleCount = x.Select(allocation => allocation.SaleLine.SaleId).Distinct().Count(),
                SoldQuantity = x.Sum(allocation => allocation.Quantity),
                SalesRevenue = x.Sum(allocation => allocation.Quantity * allocation.SaleLine.UnitPrice),
                SalesCost = x.Sum(allocation => allocation.Quantity * allocation.UnitCost)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var transferAllocations = context.StockTransferAllocations
            .AsNoTracking()
            .Where(x => x.StockTransferLine.StockTransfer.CompletedAt >= request.DateFrom &&
                        x.StockTransferLine.StockTransfer.CompletedAt < dateToExclusive)
            .Where(x => x.StockTransferLine.StockTransfer.Status == StockTransferStatus.Completed)
            .Where(x => !request.WarehouseId.HasValue ||
                        x.StockTransferLine.StockTransfer.SourceWarehouseId == request.WarehouseId.Value ||
                        x.StockTransferLine.StockTransfer.DestinationWarehouseId == request.WarehouseId.Value)
            .Where(x => !request.ProductId.HasValue || x.StockTransferLine.ProductId == request.ProductId.Value)
            .Where(x => !request.SupplierId.HasValue || x.SourceInventoryBatch.SupplierId == request.SupplierId.Value)
            .Where(x => !request.ProductCategoryId.HasValue ||
                        x.StockTransferLine.Product.ProductCategoryId == request.ProductCategoryId.Value);

        var transferSummary = await transferAllocations
            .GroupBy(_ => 1)
            .Select(x => new
            {
                TransferCount = x.Select(allocation => allocation.StockTransferLine.StockTransferId).Distinct().Count(),
                TransferredQuantity = x.Sum(allocation => allocation.Quantity),
                TransferredInQuantity = x
                    .Where(allocation => !request.WarehouseId.HasValue ||
                        allocation.StockTransferLine.StockTransfer.DestinationWarehouseId == request.WarehouseId.Value)
                    .Sum(allocation => allocation.Quantity),
                TransferredOutQuantity = x
                    .Where(allocation => !request.WarehouseId.HasValue ||
                        allocation.StockTransferLine.StockTransfer.SourceWarehouseId == request.WarehouseId.Value)
                    .Sum(allocation => allocation.Quantity)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var batches = context.InventoryBatches
            .AsNoTracking()
            .Where(x => !request.WarehouseId.HasValue || x.WarehouseId == request.WarehouseId.Value)
            .Where(x => !request.ProductId.HasValue || x.ProductId == request.ProductId.Value)
            .Where(x => !request.SupplierId.HasValue || x.SupplierId == request.SupplierId.Value)
            .Where(x => !request.ProductCategoryId.HasValue || x.Product.ProductCategoryId == request.ProductCategoryId.Value);

        var currentStock = await batches
            .GroupBy(x => new
            {
                x.WarehouseId,
                x.ProductId,
                x.Product.LowStockThreshold
            })
            .Select(x => new
            {
                OnHandQuantity = x.Sum(batch => batch.RemainingQuantity),
                InventoryValue = x.Sum(batch => batch.RemainingQuantity * batch.UnitCost),
                IsLowStock = x.Sum(batch => batch.RemainingQuantity) <= x.Key.LowStockThreshold
            })
            .ToListAsync(cancellationToken);

        var response = new GetInventorySummaryQuery.Response
        {
            PurchaseCount = purchaseSummary?.PurchaseCount ?? 0,
            PurchasedQuantity = purchaseSummary?.PurchasedQuantity ?? 0,
            PurchaseValue = purchaseSummary?.PurchaseValue ?? 0,
            SaleCount = saleSummary?.SaleCount ?? 0,
            SoldQuantity = saleSummary?.SoldQuantity ?? 0,
            SalesRevenue = saleSummary?.SalesRevenue ?? 0,
            SalesCost = saleSummary?.SalesCost ?? 0,
            TransferCount = transferSummary?.TransferCount ?? 0,
            TransferredQuantity = transferSummary?.TransferredQuantity ?? 0,
            TransferredInQuantity = transferSummary?.TransferredInQuantity ?? 0,
            TransferredOutQuantity = transferSummary?.TransferredOutQuantity ?? 0,
            CurrentInventoryQuantity = currentStock.Sum(x => x.OnHandQuantity),
            CurrentInventoryValue = currentStock.Sum(x => x.InventoryValue),
            LowStockItemCount = currentStock.Count(x => x.IsLowStock)
        };

        response.GrossProfit = response.SalesRevenue - response.SalesCost;

        return Result<GetInventorySummaryQuery.Response>.Success(response);
    }
}
