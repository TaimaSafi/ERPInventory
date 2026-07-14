using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Stock;

namespace ERPInventory.Application.Features.Inventory.StockTransfer.Command.Create;

public sealed class CreateStockTransferHandler(IAppDbContext context, IInventoryRealtimeNotifier realtimeNotifier)
    : ICommandHandler<CreateStockTransferCommand.Request, CreateStockTransferCommand.Response>
{
    public async Task<Result<CreateStockTransferCommand.Response>> Handle(CreateStockTransferCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result<CreateStockTransferCommand.Response>();

        var reference = request.Reference?.Trim().ToUpperInvariant();
        var idempotencyKey = request.IdempotencyKey?.Trim();

        var existingResponse = await GetExistingResponseAsync(idempotencyKey, cancellationToken);

        if (existingResponse is not null)
        {
            result.Data = existingResponse;
            return result;
        }

        if (request.SourceWarehouseId == request.DestinationWarehouseId)
            result.ThrowException(ErrorMessages.StockTransferWarehousesMustBeDifferent, ResultStatus.ValidationError);

        if (await context.StockTransfers.AnyAsync(x => x.Reference == reference, cancellationToken))
            result.ThrowException(ErrorMessages.StockTransferReferenceAlreadyExists, ResultStatus.ValidationError);

        var warehouseIds = new[] { request.SourceWarehouseId, request.DestinationWarehouseId };
        var existingWarehouseIds = await context.Warehouses
            .Where(x => warehouseIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (existingWarehouseIds.Count != warehouseIds.Length)
            result.ThrowException(ErrorMessages.WarehouseNotFound, ResultStatus.NotFound);

        var productIds = request.Lines.Select(x => x.ProductId).Distinct().ToList();
        var existingProductIds = await context.Products
            .Where(x => productIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (existingProductIds.Count != productIds.Count)
            result.ThrowException(ErrorMessages.ProductNotFound, ResultStatus.NotFound);

        var completedAt = DateTime.UtcNow;
        var stockTransfer = new StockTransferModel
        {
            Id = Guid.NewGuid(),
            Reference = reference,
            IdempotencyKey = idempotencyKey,
            Status = StockTransferStatus.Completed,
            CompletedAt = completedAt,
            SourceWarehouseId = request.SourceWarehouseId,
            DestinationWarehouseId = request.DestinationWarehouseId
        };

        var transferLines = new List<StockTransferLineModel>();
        var destinationBatches = new List<InventoryBatchModel>();
        var transferAllocations = new List<StockTransferAllocationModel>();
        var allocationResponses = new List<CreateStockTransferCommand.Response.AllocationResponse>();

        try
        {
            await context.ExecuteInTransactionAsync(async transactionCancellationToken =>
            {
                await context.StockTransfers.AddAsync(stockTransfer, transactionCancellationToken);
                await context.SaveChangesAsync(transactionCancellationToken);

                foreach (var requestLine in request.Lines)
                {
                    var transferLineId = Guid.NewGuid();
                    var remainingQuantityToAllocate = requestLine.Quantity;

                    var sourceBatches = await context.InventoryBatches
                        .AsNoTracking()
                        .Where(x => x.WarehouseId == request.SourceWarehouseId &&
                                    x.ProductId == requestLine.ProductId &&
                                    x.RemainingQuantity > 0)
                        .OrderBy(x => x.ReceivedAt)
                        .ThenBy(x => x.Id)
                        .Select(x => new
                        {
                            x.Id,
                            x.BatchNumber,
                            x.RemainingQuantity,
                            x.UnitCost,
                            x.SupplierId
                        })
                        .ToListAsync(transactionCancellationToken);

                    if (sourceBatches.Sum(x => x.RemainingQuantity) < requestLine.Quantity)
                        result.ThrowException(ErrorMessages.InsufficientStock, ResultStatus.ValidationError);

                    transferLines.Add(new StockTransferLineModel
                    {
                        Id = transferLineId,
                        StockTransferId = stockTransfer.Id,
                        ProductId = requestLine.ProductId,
                        Quantity = requestLine.Quantity
                    });

                    foreach (var sourceBatch in sourceBatches)
                    {
                        if (remainingQuantityToAllocate <= 0)
                            break;

                        var quantityToTake = Math.Min(sourceBatch.RemainingQuantity, remainingQuantityToAllocate);

                        var affectedRows = await context.InventoryBatches
                            .Where(x => x.Id == sourceBatch.Id && x.RemainingQuantity >= quantityToTake)
                            .ExecuteUpdateAsync(setters => setters
                                .SetProperty(x => x.RemainingQuantity, x => x.RemainingQuantity - quantityToTake),
                                transactionCancellationToken);

                        if (affectedRows != 1)
                            result.ThrowException(ErrorMessages.InventoryConcurrencyConflict, ResultStatus.ValidationError);

                        var destinationBatchId = Guid.NewGuid();
                        var destinationBatchNumber =
                            $"TRANSFER-{completedAt:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8]}";

                        destinationBatches.Add(new InventoryBatchModel
                        {
                            Id = destinationBatchId,
                            BatchNumber = destinationBatchNumber,
                            OriginalQuantity = quantityToTake,
                            RemainingQuantity = quantityToTake,
                            UnitCost = sourceBatch.UnitCost,
                            ReceivedAt = completedAt,
                            WarehouseId = request.DestinationWarehouseId,
                            ProductId = requestLine.ProductId,
                            SupplierId = sourceBatch.SupplierId
                        });

                        transferAllocations.Add(new StockTransferAllocationModel
                        {
                            Id = Guid.NewGuid(),
                            StockTransferLineId = transferLineId,
                            SourceInventoryBatchId = sourceBatch.Id,
                            DestinationInventoryBatchId = destinationBatchId,
                            Quantity = quantityToTake
                        });

                        allocationResponses.Add(new CreateStockTransferCommand.Response.AllocationResponse
                        {
                            StockTransferLineId = transferLineId,
                            ProductId = requestLine.ProductId,
                            SourceInventoryBatchId = sourceBatch.Id,
                            SourceBatchNumber = sourceBatch.BatchNumber,
                            DestinationInventoryBatchId = destinationBatchId,
                            DestinationBatchNumber = destinationBatchNumber,
                            Quantity = quantityToTake,
                            UnitCost = sourceBatch.UnitCost
                        });

                        remainingQuantityToAllocate -= quantityToTake;
                    }
                }

                await context.StockTransferLines.AddRangeAsync(transferLines, transactionCancellationToken);
                await context.InventoryBatches.AddRangeAsync(destinationBatches, transactionCancellationToken);
                await context.StockTransferAllocations.AddRangeAsync(transferAllocations, transactionCancellationToken);

                await context.SaveChangesAsync(transactionCancellationToken);
            }, cancellationToken);
        }
        catch (DbUpdateException)
        {
            existingResponse = await GetExistingResponseAsync(idempotencyKey, cancellationToken);

            if (existingResponse is null)
                throw;

            result.Data = existingResponse;
            return result;
        }

        var stockChanges = request.Lines
            .SelectMany(x => new[]
            {
                new InventoryStockChange
                {
                    WarehouseId = request.SourceWarehouseId,
                    ProductId = x.ProductId,
                    QuantityChange = -x.Quantity,
                    MovementType = InventoryMovementType.TransferOut,
                    OccurredAt = completedAt
                },
                new InventoryStockChange
                {
                    WarehouseId = request.DestinationWarehouseId,
                    ProductId = x.ProductId,
                    QuantityChange = x.Quantity,
                    MovementType = InventoryMovementType.TransferIn,
                    OccurredAt = completedAt
                }
            })
            .ToList();

        await realtimeNotifier.PublishAsync(stockChanges, cancellationToken);

        result.Data = new CreateStockTransferCommand.Response
        {
            StockTransferId = stockTransfer.Id,
            Reference = stockTransfer.Reference,
            Status = stockTransfer.Status,
            CompletedAt = stockTransfer.CompletedAt,
            Allocations = allocationResponses
        };

        return result;
    }

    private async Task<CreateStockTransferCommand.Response> GetExistingResponseAsync(string idempotencyKey, CancellationToken cancellationToken)
        => await context.StockTransfers
            .AsNoTracking()
            .Where(x => x.IdempotencyKey == idempotencyKey)
            .Select(x => new CreateStockTransferCommand.Response
            {
                StockTransferId = x.Id,
                Reference = x.Reference,
                Status = x.Status,
                CompletedAt = x.CompletedAt,
                Allocations = x.Lines
                    .SelectMany(line => line.Allocations.Select(allocation =>
                        new CreateStockTransferCommand.Response.AllocationResponse
                        {
                            StockTransferLineId = line.Id,
                            ProductId = line.ProductId,
                            SourceInventoryBatchId = allocation.SourceInventoryBatchId,
                            SourceBatchNumber = allocation.SourceInventoryBatch.BatchNumber,
                            DestinationInventoryBatchId = allocation.DestinationInventoryBatchId,
                            DestinationBatchNumber = allocation.DestinationInventoryBatch.BatchNumber,
                            Quantity = allocation.Quantity,
                            UnitCost = allocation.SourceInventoryBatch.UnitCost
                        }))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
}
