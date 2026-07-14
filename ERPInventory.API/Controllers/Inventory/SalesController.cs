using ERPInventory.Application.Features.Inventory.Sale.Command.Create;
using ERPInventory.API.Swagger;
using MediatR;

namespace ERPInventory.API.Controllers.Inventory;

[Route("api/erp/[controller]/[action]")]
[ApiController]
public sealed class SalesController(ISender sender) : ControllerBase
{
    [HttpPost]
    [Produces(typeof(CreateSaleCommand.Response))]
    [SwaggerOperationDescription(
        "Create a sale using FIFO stock allocation.",
        "Allocates stock from the oldest available inventory batches, records StockAllocations, and prevents negative stock using atomic conditional updates.")]
    public async Task<IActionResult> Create(CreateSaleCommand.Request request) =>
        (await sender.Send(request)).GetResult();
}
