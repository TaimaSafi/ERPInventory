using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ERPInventory.API.Hubs;

[Authorize]
public sealed class InventoryHub : Hub
{
}
