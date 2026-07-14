using ERPInventory.Application.Features.Inventory.Product.Command.Add;
using ERPInventory.Application.Features.Inventory.Product.Command.Delete;
using ERPInventory.Application.Features.Inventory.Product.Command.Update;
using ERPInventory.Application.Features.Inventory.Product.Query.GetAll;
using ERPInventory.Application.Features.Inventory.Product.Query.GetDetails;
using MediatR;

namespace ERPInventory.API.Controllers.Inventory;

[Route("api/erp/[controller]/[action]")]
[ApiController]
public sealed class ProductController(ISender sender) : ControllerBase
{
    [HttpGet]
    [Produces(typeof(GetAllDataResponse<GetAllProductQuery.Response>))]
    public async Task<IActionResult> GetAll([FromQuery] GetAllProductQuery.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpGet]
    [Produces(typeof(GetDetailsProductQuery.Response))]
    public async Task<IActionResult> GetDetails([FromQuery] GetDetailsProductQuery.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpPost]
    public async Task<IActionResult> Add(AddProductCommand.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpPut]
    public async Task<IActionResult> Update(UpdateProductCommand.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpDelete]
    public async Task<IActionResult> Delete([FromQuery] DeleteProductCommand.Request request) =>
        (await sender.Send(request)).GetResult();
}
