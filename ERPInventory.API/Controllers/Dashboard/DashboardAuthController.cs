using ERPInventory.Application.Features.Dashboard.Auth.Login;
using MediatR;

namespace ERPInventory.API.Controllers.Dashboard
{
    [Route("api/Dashboard/[controller]/[action]")]
    [ApiController]
    public class DashboardAuthController(ISender sender) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> Login(LoginCommand.Request request)
        {
            var result = await sender.Send(request);
            return result.GetResult();
        }
    }
}
