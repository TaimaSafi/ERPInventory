using ERPInventory.Application.Features.Inventory.Supplier.Command.Add;
using ERPInventory.Application.Features.Inventory.Supplier.Command.Delete;
using ERPInventory.Application.Features.Inventory.Supplier.Command.Update;
using ERPInventory.Application.Features.Inventory.Supplier.Query.GetAll;
using ERPInventory.Application.Features.Inventory.Supplier.Query.GetDetails;
using MediatR;

namespace ERPInventory.API.Controllers.Inventory;

[Route("api/erp/[controller]/[action]")]
[ApiController]
public sealed class SupplierController(ISender sender) : ControllerBase
{
    [HttpGet]
    [Produces(typeof(GetAllDataResponse<GetAllSupplierQuery.Response>))]
    public async Task<IActionResult> GetAll([FromQuery] GetAllSupplierQuery.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpGet]
    [Produces(typeof(GetDetailsSupplierQuery.Response))]
    public async Task<IActionResult> GetDetails([FromQuery] GetDetailsSupplierQuery.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpPost]
    public async Task<IActionResult> Add(AddSupplierCommand.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpPut]
    public async Task<IActionResult> Update(UpdateSupplierCommand.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpDelete]
    public async Task<IActionResult> Delete([FromQuery] DeleteSupplierCommand.Request request) =>
        (await sender.Send(request)).GetResult();
}
