using ERPInventory.Application.Features.Inventory.Purchase.Command.Receive;
using ERPInventory.API.Swagger;
using MediatR;

namespace ERPInventory.API.Controllers.Inventory;

[Route("api/erp/[controller]/[action]")]
[ApiController]
public sealed class PurchasesController(ISender sender) : ControllerBase
{
    [HttpPost]
    [Produces(typeof(ReceivePurchaseCommand.Response))]
    [SwaggerOperationDescription(
        "Receive purchased products into a warehouse.",
        "Creates the Purchase, PurchaseLines, and InventoryBatches in one database transaction. Each received line creates a batch with original and remaining quantity initialized from the purchased quantity.")]
    public async Task<IActionResult> Receive(ReceivePurchaseCommand.Request request) =>
        (await sender.Send(request)).GetResult();
}
