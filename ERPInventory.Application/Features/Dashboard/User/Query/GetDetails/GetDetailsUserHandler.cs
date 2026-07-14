namespace ERPInventory.Application.Features.Dashboard.User.Query.GetDetails;

public class GetDetailsUserHandler : BaseService, IQueryHandler<GetDetailsUserQuery.Request, GetDetailsUserQuery.Response>
{
    public GetDetailsUserHandler(IAppDbContext context, IHttpContextAccessor httpContextAccessor) : base(context, httpContextAccessor)
    {

    }

    public async Task<Result<GetDetailsUserQuery.Response>> Handle(GetDetailsUserQuery.Request request, CancellationToken cancellationToken)
    {
        var result = new Result<GetDetailsUserQuery.Response>();

        if (!await context.User.AnyAsync(x => x.Id == request.Id))
            result.ThrowException(ErrorMessages.UserNotFound, ResultStatus.NotFound);

        result.Data = await context.User
            .AsNoTracking()
            .Where(e => e.Id == request.Id)
            .Select(u => new GetDetailsUserQuery.Response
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

            }).FirstOrDefaultAsync();

        return result;
    }
}

