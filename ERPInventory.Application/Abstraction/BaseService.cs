using System.Security.Claims;

namespace ERPInventory.Application.Abstraction;

public class BaseService
{
    protected Guid UserId => GetUserId();

    protected IAppDbContext context;
    protected readonly IHttpContextAccessor _httpContextAccessor;

    public BaseService(IAppDbContext context, IHttpContextAccessor httpContextAccessor)
    {
        this.context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    private Guid GetUserId()
    {
        var id = Guid.Empty;
        try
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext?.User?.Identity is { IsAuthenticated: true })
            {
                id = Guid.Parse(httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty);
            }
        }
        catch (Exception)
        {
            id = Guid.Empty;
        }

        return id;
    }

}
