using System.Linq.Dynamic.Core;

namespace ERPInventory.Application.Features.Dashboard.User.Query.GetAll;

public class GetAllUserHandler : BaseService, IQueryHandler<GetAllUserQuery.Request, GetAllDataResponse<GetAllUserQuery.Response>>
{
    private readonly ParsingConfig _dynamicLinqConfig;

    public GetAllUserHandler(IAppDbContext context, IHttpContextAccessor httpContextAccessor, ParsingConfig dynamicLinqConfig) : base(context, httpContextAccessor)
    {
        _dynamicLinqConfig = dynamicLinqConfig;
    }

    public async Task<Result<GetAllDataResponse<GetAllUserQuery.Response>>> Handle(GetAllUserQuery.Request request, CancellationToken cancellationToken)
    {
        var result = new Result<GetAllDataResponse<GetAllUserQuery.Response>>();

        var query = context.User.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var search = request.Query.Trim();

            query = query.Where(x =>
                x.FirstName.Contains(search) ||
                x.LastName.Contains(search) ||
                x.Email.Contains(search) ||
                x.PhoneNumber.Contains(search));
        }


        result.Data = await query
            .Select(u => new GetAllUserQuery.Response
            {
                Id = u.Id,
                Email = u.Email,
                Address = u.Address,
                LastName = u.LastName,
                FirstName = u.FirstName,
                BirthDate = u.BirthDate,
                GenderType = u.GenderType,
                PhoneNumber = u.PhoneNumber,
                CreatedById = u.CreatedById,
                CreatedByName = u.CreatedBy != null ? u.CreatedBy.FirstName + " " + u.CreatedBy.LastName : string.Empty,
                CreatedAt = u.CreatedAt

            }).PaginateAsync(request);

        return result;
    }
}
