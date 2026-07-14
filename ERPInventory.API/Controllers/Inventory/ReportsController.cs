using ERPInventory.Application.Features.Inventory.Reporting.Query.GetInventoryMovements;
using ERPInventory.Application.Features.Inventory.Reporting.Query.GetInventorySummary;
using ERPInventory.Application.Features.Inventory.Reporting.Query.GetStockOnHand;
using ERPInventory.API.Swagger;
using MediatR;

namespace ERPInventory.API.Controllers.Inventory;

[Route("api/erp/[controller]/[action]")]
[ApiController]
public sealed class ReportsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [Produces(typeof(GetAllDataResponse<GetStockOnHandQuery.Response>))]
    [SwaggerOperationDescription(
        "Get current stock on hand.",
        "Returns current inventory quantities by product and warehouse, including low-stock status and inventory value.")]
    public async Task<IActionResult> StockOnHand([FromQuery] GetStockOnHandQuery.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpGet]
    [Produces(typeof(GetAllDataResponse<GetInventoryMovementsQuery.Response>))]
    [SwaggerOperationDescription(
        "Get inventory movement history.",
        "Returns purchase, sale, transfer-in, and transfer-out movements with filters such as warehouse, product, supplier, category, and date range.")]
    public async Task<IActionResult> InventoryMovements([FromQuery] GetInventoryMovementsQuery.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpGet]
    [Produces(typeof(GetInventorySummaryQuery.Response))]
    [SwaggerOperationDescription(
        "Get inventory summary.",
        "Returns inbound quantity, outbound quantity, net movement, current stock, low-stock status, and inventory value for the selected filters.")]
    public async Task<IActionResult> InventorySummary([FromQuery] GetInventorySummaryQuery.Request request) =>
        (await sender.Send(request)).GetResult();
}
