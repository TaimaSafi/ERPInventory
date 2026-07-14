using ERPInventory.Domain.Models.Sale;

namespace ERPInventory.Application.Features.Inventory.Sale.Command.Create;

public sealed class CreateSaleHandler(IAppDbContext context, IInventoryRealtimeNotifier realtimeNotifier)
    : ICommandHandler<CreateSaleCommand.Request, CreateSaleCommand.Response>
{
    public async Task<Result<CreateSaleCommand.Response>> Handle(CreateSaleCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result<CreateSaleCommand.Response>();

        var reference = request.Reference?.Trim().ToUpperInvariant();

        if (await context.Sales.AnyAsync(x => x.Reference == reference, cancellationToken))
            result.ThrowException(ErrorMessages.SaleReferenceAlreadyExists, ResultStatus.ValidationError);

        if (!await context.Warehouses.AnyAsync(x => x.Id == request.WarehouseId, cancellationToken))
            result.ThrowException(ErrorMessages.WarehouseNotFound, ResultStatus.NotFound);

        var productIds = request.Lines.Select(x => x.ProductId).Distinct().ToList();
        var existingProductIds = await context.Products
            .Where(x => productIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (existingProductIds.Count != productIds.Count)
            result.ThrowException(ErrorMessages.ProductNotFound, ResultStatus.NotFound);

        var sale = new SaleModel
        {
            Id = Guid.NewGuid(),
            Reference = reference,
            SoldAt = request.SoldAt,
            WarehouseId = request.WarehouseId
        };

        var saleLines = new List<SaleLineModel>();
        var stockAllocations = new List<StockAllocationModel>();
        var allocationResponses = new List<CreateSaleCommand.Response.AllocationResponse>();

        await context.ExecuteInTransactionAsync(async transactionCancellationToken =>
        {
            foreach (var requestLine in request.Lines)
            {
                var saleLineId = Guid.NewGuid();
                var remainingQuantityToAllocate = requestLine.Quantity;

                var batches = await context.InventoryBatches
                    .AsNoTracking()
                    .Where(x => x.WarehouseId == request.WarehouseId &&
                                x.ProductId == requestLine.ProductId &&
                                x.RemainingQuantity > 0)
                    .OrderBy(x => x.ReceivedAt)
                    .ThenBy(x => x.Id)
                    .Select(x => new
                    {
                        x.Id,
                        x.BatchNumber,
                        x.RemainingQuantity,
                        x.UnitCost
                    })
                    .ToListAsync(transactionCancellationToken);

                if (batches.Sum(x => x.RemainingQuantity) < requestLine.Quantity)
                    result.ThrowException(ErrorMessages.InsufficientStock, ResultStatus.ValidationError);

                saleLines.Add(new SaleLineModel
                {
                    Id = saleLineId,
                    SaleId = sale.Id,
                    ProductId = requestLine.ProductId,
                    Quantity = requestLine.Quantity,
                    UnitPrice = requestLine.UnitPrice
                });

                foreach (var batch in batches)
                {
                    if (remainingQuantityToAllocate <= 0)
                        break;

                    var quantityToTake = Math.Min(batch.RemainingQuantity, remainingQuantityToAllocate);

                    var affectedRows = await context.InventoryBatches
                        .Where(x => x.Id == batch.Id && x.RemainingQuantity >= quantityToTake)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.RemainingQuantity, x => x.RemainingQuantity - quantityToTake),
                            transactionCancellationToken);

                    if (affectedRows != 1)
                        result.ThrowException(ErrorMessages.InventoryConcurrencyConflict, ResultStatus.ValidationError);

                    stockAllocations.Add(new StockAllocationModel
                    {
                        Id = Guid.NewGuid(),
                        SaleLineId = saleLineId,
                        InventoryBatchId = batch.Id,
                        Quantity = quantityToTake,
                        UnitCost = batch.UnitCost
                    });

                    allocationResponses.Add(new CreateSaleCommand.Response.AllocationResponse
                    {
                        SaleLineId = saleLineId,
                        InventoryBatchId = batch.Id,
                        BatchNumber = batch.BatchNumber,
                        ProductId = requestLine.ProductId,
                        Quantity = quantityToTake,
                        UnitCost = batch.UnitCost
                    });

                    remainingQuantityToAllocate -= quantityToTake;
                }
            }

            await context.Sales.AddAsync(sale, transactionCancellationToken);
            await context.SaleLines.AddRangeAsync(saleLines, transactionCancellationToken);
            await context.StockAllocations.AddRangeAsync(stockAllocations, transactionCancellationToken);

            await context.SaveChangesAsync(transactionCancellationToken);
        }, cancellationToken);

        await realtimeNotifier.PublishAsync(request.Lines
            .Select(x => new InventoryStockChange
            {
                WarehouseId = request.WarehouseId,
                ProductId = x.ProductId,
                QuantityChange = -x.Quantity,
                MovementType = InventoryMovementType.Sale,
                OccurredAt = request.SoldAt
            })
            .ToList(), cancellationToken);

        result.Data = new CreateSaleCommand.Response
        {
            SaleId = sale.Id,
            Reference = sale.Reference,
            Allocations = allocationResponses
        };

        return result;
    }
}
