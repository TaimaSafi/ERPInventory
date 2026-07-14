using ERPInventory.Application.Features.Inventory.Warehouse.Command.Add;
using ERPInventory.Application.Features.Inventory.Warehouse.Command.Delete;
using ERPInventory.Application.Features.Inventory.Warehouse.Command.Update;
using ERPInventory.Application.Features.Inventory.Warehouse.Query.GetAll;
using ERPInventory.Application.Features.Inventory.Warehouse.Query.GetDetails;
using MediatR;

namespace ERPInventory.API.Controllers.Inventory;

[Route("api/erp/[controller]/[action]")]
[ApiController]
public sealed class WarehouseController(ISender sender) : ControllerBase
{
    [HttpGet]
    [Produces(typeof(GetAllDataResponse<GetAllWarehouseQuery.Response>))]
    public async Task<IActionResult> GetAll([FromQuery] GetAllWarehouseQuery.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpGet]
    [Produces(typeof(GetDetailsWarehouseQuery.Response))]
    public async Task<IActionResult> GetDetails([FromQuery] GetDetailsWarehouseQuery.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpPost]
    public async Task<IActionResult> Add(AddWarehouseCommand.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpPut]
    public async Task<IActionResult> Update(UpdateWarehouseCommand.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpDelete]
    public async Task<IActionResult> Delete([FromQuery] DeleteWarehouseCommand.Request request) =>
        (await sender.Send(request)).GetResult();
}
