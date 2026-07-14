using ERPInventory.Domain.Models.Inventory;
using ERPInventory.Domain.Models.Purchase;

namespace ERPInventory.Application.Features.Inventory.Purchase.Command.Receive;

public sealed class ReceivePurchaseHandler(IAppDbContext context, IInventoryRealtimeNotifier realtimeNotifier)
    : ICommandHandler<ReceivePurchaseCommand.Request, ReceivePurchaseCommand.Response>
{
    public async Task<Result<ReceivePurchaseCommand.Response>> Handle(ReceivePurchaseCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result<ReceivePurchaseCommand.Response>();

        var reference = request.Reference?.Trim().ToUpperInvariant();

        if (await context.Purchases.AnyAsync(x => x.Reference == reference, cancellationToken))
            result.ThrowException(ErrorMessages.PurchaseReferenceAlreadyExists, ResultStatus.ValidationError);

        if (!await context.Suppliers.AnyAsync(x => x.Id == request.SupplierId, cancellationToken))
            result.ThrowException(ErrorMessages.SupplierNotFound, ResultStatus.NotFound);

        if (!await context.Warehouses.AnyAsync(x => x.Id == request.WarehouseId, cancellationToken))
            result.ThrowException(ErrorMessages.WarehouseNotFound, ResultStatus.NotFound);

        var productIds = request.Lines.Select(x => x.ProductId).Distinct().ToList();
        var existingProductIds = await context.Products
            .Where(x => productIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (existingProductIds.Count != productIds.Count)
            result.ThrowException(ErrorMessages.ProductNotFound, ResultStatus.NotFound);

        var purchase = new PurchaseModel
        {
            Id = Guid.NewGuid(),
            Reference = reference,
            ReceivedAt = request.ReceivedAt,
            SupplierId = request.SupplierId,
            WarehouseId = request.WarehouseId
        };

        var purchaseLines = new List<PurchaseLineModel>();
        var inventoryBatches = new List<InventoryBatchModel>();
        var batchResponses = new List<ReceivePurchaseCommand.Response.BatchResponse>();

        foreach (var requestLine in request.Lines)
        {
            var purchaseLineId = Guid.NewGuid();
            var inventoryBatchId = Guid.NewGuid();
            var batchNumber = $"BATCH-{request.ReceivedAt:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8]}";

            purchaseLines.Add(new PurchaseLineModel
            {
                Id = purchaseLineId,
                PurchaseId = purchase.Id,
                ProductId = requestLine.ProductId,
                Quantity = requestLine.Quantity,
                UnitCost = requestLine.UnitCost
            });

            inventoryBatches.Add(new InventoryBatchModel
            {
                Id = inventoryBatchId,
                BatchNumber = batchNumber,
                OriginalQuantity = requestLine.Quantity,
                RemainingQuantity = requestLine.Quantity,
                UnitCost = requestLine.UnitCost,
                ReceivedAt = request.ReceivedAt,
                WarehouseId = request.WarehouseId,
                ProductId = requestLine.ProductId,
                SupplierId = request.SupplierId,
                PurchaseLineId = purchaseLineId
            });

            batchResponses.Add(new ReceivePurchaseCommand.Response.BatchResponse
            {
                PurchaseLineId = purchaseLineId,
                InventoryBatchId = inventoryBatchId,
                BatchNumber = batchNumber,
                ProductId = requestLine.ProductId,
                OriginalQuantity = requestLine.Quantity,
                RemainingQuantity = requestLine.Quantity
            });
        }

        await context.ExecuteInTransactionAsync(async transactionCancellationToken =>
        {
            await context.Purchases.AddAsync(purchase, transactionCancellationToken);
            await context.PurchaseLines.AddRangeAsync(purchaseLines, transactionCancellationToken);
            await context.InventoryBatches.AddRangeAsync(inventoryBatches, transactionCancellationToken);

            await context.SaveChangesAsync(transactionCancellationToken);
        }, cancellationToken);

        await realtimeNotifier.PublishAsync(request.Lines
            .Select(x => new InventoryStockChange
            {
                WarehouseId = request.WarehouseId,
                ProductId = x.ProductId,
                QuantityChange = x.Quantity,
                MovementType = InventoryMovementType.PurchaseReceipt,
                OccurredAt = request.ReceivedAt
            })
            .ToList(), cancellationToken);

        result.Data = new ReceivePurchaseCommand.Response
        {
            PurchaseId = purchase.Id,
            Reference = purchase.Reference,
            Batches = batchResponses
        };

        return result;
    }
}
