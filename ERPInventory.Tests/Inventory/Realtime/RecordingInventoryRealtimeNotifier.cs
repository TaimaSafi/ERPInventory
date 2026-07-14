using ERPInventory.Application.Abstraction.Realtime;

namespace ERPInventory.Tests.Inventory.Realtime;

public sealed class RecordingInventoryRealtimeNotifier : IInventoryRealtimeNotifier
{
    public List<InventoryStockChange> Changes { get; } = [];

    public Task PublishAsync(
        IReadOnlyCollection<InventoryStockChange> changes,
        CancellationToken cancellationToken = default)
    {
        Changes.AddRange(changes);
        return Task.CompletedTask;
    }
}
