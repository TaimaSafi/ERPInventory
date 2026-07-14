using ERPInventory.Application.Features.Inventory.StockTransfer.Command.Create;
using ERPInventory.API.Swagger;
using MediatR;

namespace ERPInventory.API.Controllers.Inventory;

[Route("api/erp/[controller]/[action]")]
[ApiController]
public sealed class StockTransfersController(ISender sender) : ControllerBase
{
    [HttpPost]
    [Produces(typeof(CreateStockTransferCommand.Response))]
    [SwaggerOperationDescription(
        "Transfer stock between warehouses.",
        "Deducts stock from source warehouse batches using FIFO and creates destination warehouse batches in one database transaction.")]
    public async Task<IActionResult> Create(CreateStockTransferCommand.Request request) =>
        (await sender.Send(request)).GetResult();
}
