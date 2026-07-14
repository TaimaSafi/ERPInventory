using ERPInventory.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace ERPInventory.Api.Authorization;

public class DashboardAuthorized : AuthorizeAttribute, IAuthorizationFilter
{
    public DashboardAuthorized(string permission)
    {
    }


    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var _context = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        string token = context.HttpContext.Request.Headers.Authorization.ToString().Split(" ")[1];

        var handler = new JwtSecurityTokenHandler();
        var jsonToken = handler.ReadToken(token) as JwtSecurityToken;
        string user = jsonToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
        string email = jsonToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;

        if (!Guid.TryParse(user, out var userId))
            throw new UnAuthorizedException(ErrorMessages.UnAuthenticated.ToString());

        var sessionExists = _context.Session.Any(s => s.UserId == userId);
        if (!sessionExists)
            throw new UnAuthorizedException(ErrorMessages.UnAuthenticated.ToString());

    }
}