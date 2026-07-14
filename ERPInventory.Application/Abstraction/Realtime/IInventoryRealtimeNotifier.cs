namespace ERPInventory.Application.Abstraction.Realtime;

public interface IInventoryRealtimeNotifier
{
    Task PublishAsync(
        IReadOnlyCollection<InventoryStockChange> changes,
        CancellationToken cancellationToken = default);
}

public sealed class InventoryStockChange
{
    public Guid WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public decimal QuantityChange { get; set; }
    public InventoryMovementType MovementType { get; set; }
    public DateTime OccurredAt { get; set; }
}
