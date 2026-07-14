using ERPInventory.API.Hubs;
using ERPInventory.Application.Abstraction.Persistence;
using ERPInventory.Application.Abstraction.Realtime;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ERPInventory.API.Realtime;

public sealed class SignalRInventoryRealtimeNotifier(IAppDbContext context, IHubContext<InventoryHub> hubContext, ILogger<SignalRInventoryRealtimeNotifier> logger)
    : IInventoryRealtimeNotifier
{
    public async Task PublishAsync(IReadOnlyCollection<InventoryStockChange> changes, CancellationToken cancellationToken = default)
    {
        if (changes.Count == 0)
            return;

        try
        {
            var productIds = changes.Select(x => x.ProductId).Distinct().ToList();
            var warehouseIds = changes.Select(x => x.WarehouseId).Distinct().ToList();

            var products = await context.Products
                .AsNoTracking()
                .Where(x => productIds.Contains(x.Id))
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    x.Sku,
                    x.LowStockThreshold
                })
                .ToDictionaryAsync(x => x.Id, cancellationToken);

            var quantities = await context.InventoryBatches
                .AsNoTracking()
                .Where(x => productIds.Contains(x.ProductId) && warehouseIds.Contains(x.WarehouseId))
                .GroupBy(x => new { x.WarehouseId, x.ProductId })
                .Select(x => new
                {
                    x.Key.WarehouseId,
                    x.Key.ProductId,
                    CurrentQuantity = x.Sum(batch => batch.RemainingQuantity)
                })
                .ToListAsync(cancellationToken);

            var quantitiesByStock = quantities.ToDictionary(
                x => (x.WarehouseId, x.ProductId),
                x => x.CurrentQuantity);

            foreach (var change in changes)
            {
                if (!products.TryGetValue(change.ProductId, out var product))
                    continue;

                quantitiesByStock.TryGetValue(
                    (change.WarehouseId, change.ProductId),
                    out var currentQuantity);

                var update = new InventoryStockUpdate
                {
                    WarehouseId = change.WarehouseId,
                    ProductId = change.ProductId,
                    ProductName = product.Name,
                    Sku = product.Sku,
                    QuantityChange = change.QuantityChange,
                    CurrentQuantity = currentQuantity,
                    LowStockThreshold = product.LowStockThreshold,
                    IsLowStock = currentQuantity <= product.LowStockThreshold,
                    MovementType = change.MovementType,
                    OccurredAt = change.OccurredAt
                };

                await hubContext.Clients.All.SendAsync("StockChanged", update, cancellationToken);

                if (change.QuantityChange < 0 && update.IsLowStock)
                    await hubContext.Clients.All.SendAsync("LowStockAlert", update, cancellationToken);
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Inventory was updated, but its real-time notification could not be sent.");
        }
    }
}

public sealed class InventoryStockUpdate
{
    public Guid WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public decimal QuantityChange { get; set; }
    public decimal CurrentQuantity { get; set; }
    public decimal LowStockThreshold { get; set; }
    public bool IsLowStock { get; set; }
    public InventoryMovementType MovementType { get; set; }
    public DateTime OccurredAt { get; set; }
}
