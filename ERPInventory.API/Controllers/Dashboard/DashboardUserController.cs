using ERPInventory.Application.Features.Dashboard.User.Command.Add;
using ERPInventory.Application.Features.Dashboard.User.Command.Delete;
using ERPInventory.Application.Features.Dashboard.User.Command.Update;
using ERPInventory.Application.Features.Dashboard.User.Query.GetAll;
using ERPInventory.Application.Features.Dashboard.User.Query.GetDetails;
using MediatR;

namespace ERPInventory.API.Controllers.Dashboard
{
    [Route("api/Dashboard/[controller]/[action]")]
    [ApiController]
    public class DashboardUserController(ISender sender) : ControllerBase
    {
        [HttpGet]
        [Produces(typeof(GetAllDataResponse<GetAllUserQuery.Response>))]
        public async Task<IActionResult> GetAllUser([FromQuery] GetAllUserQuery.Request request)
        {
            var result = await sender.Send(request);
            return result.GetResult();
        }

        [HttpGet]
        [Produces(typeof(GetDetailsUserQuery.Response))]
        public async Task<IActionResult> GetDetailsUser([FromQuery] GetDetailsUserQuery.Request request)
        {
            var result = await sender.Send(request);
            return result.GetResult();
        }

        [HttpPost]
        public async Task<IActionResult> AddUser(AddUserCommand.Request request)
        {
            var result = await sender.Send(request);
            return result.GetResult();
        }

        [HttpPut]
        public async Task<IActionResult> UpdateUser(UpdateUserCommand.Request request)
        {
            var result = await sender.Send(request);
            return result.GetResult();
        }

        [HttpDelete]
        public async Task<IActionResult> DeleteUser([FromQuery] DeleteUserCommand.Request request)
        {
            var result = await sender.Send(request);
            return result.GetResult();
        }
    }
}

