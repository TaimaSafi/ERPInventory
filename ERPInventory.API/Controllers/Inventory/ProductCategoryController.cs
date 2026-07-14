using ERPInventory.Application.Features.Inventory.ProductCategory.Command.Add;
using ERPInventory.Application.Features.Inventory.ProductCategory.Command.Delete;
using ERPInventory.Application.Features.Inventory.ProductCategory.Command.Update;
using ERPInventory.Application.Features.Inventory.ProductCategory.Query.GetAll;
using ERPInventory.Application.Features.Inventory.ProductCategory.Query.GetDetails;
using MediatR;

namespace ERPInventory.API.Controllers.Inventory;

[Route("api/erp/[controller]/[action]")]
[ApiController]
public sealed class ProductCategoryController(ISender sender) : ControllerBase
{
    [HttpGet]
    [Produces(typeof(GetAllDataResponse<GetAllProductCategoryQuery.Response>))]
    public async Task<IActionResult> GetAll([FromQuery] GetAllProductCategoryQuery.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpGet]
    [Produces(typeof(GetDetailsProductCategoryQuery.Response))]
    public async Task<IActionResult> GetDetails([FromQuery] GetDetailsProductCategoryQuery.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpPost]
    public async Task<IActionResult> Add(AddProductCategoryCommand.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpPut]
    public async Task<IActionResult> Update(UpdateProductCategoryCommand.Request request) =>
        (await sender.Send(request)).GetResult();

    [HttpDelete]
    public async Task<IActionResult> Delete([FromQuery] DeleteProductCategoryCommand.Request request) =>
        (await sender.Send(request)).GetResult();
}
