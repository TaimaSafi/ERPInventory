using System.Linq.Dynamic.Core;

namespace ERPInventory.Application.Features.Inventory.Supplier.Query.GetAll;

public sealed class GetAllSupplierHandler(IAppDbContext context, IHttpContextAccessor httpContextAccessor, ParsingConfig parsingConfig)
    : BaseService(context, httpContextAccessor), IQueryHandler<GetAllSupplierQuery.Request, GetAllDataResponse<GetAllSupplierQuery.Response>>
{
    public async Task<Result<GetAllDataResponse<GetAllSupplierQuery.Response>>> Handle(GetAllSupplierQuery.Request request, CancellationToken cancellationToken)
    {
        var query = context.Suppliers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var search = request.Query.Trim();

            query = query.Where(x =>
                x.Name.Contains(search) ||
                x.Code.Contains(search) ||
                (x.Email != null && x.Email.Contains(search)) ||
                (x.PhoneNumber != null && x.PhoneNumber.Contains(search)));
        }

        var data = query.OrderBy(x => x.Name).Select(x => new GetAllSupplierQuery.Response
        {
            Id = x.Id,
            Code = x.Code,
            Name = x.Name,
            PhoneNumber = x.PhoneNumber,
            Email = x.Email,
            CreatedById = x.CreatedById,
            CreatedByName = x.CreatedBy != null ? x.CreatedBy.FirstName + " " + x.CreatedBy.LastName : string.Empty,
            CreatedAt = x.CreatedAt
        });

        return Result<GetAllDataResponse<GetAllSupplierQuery.Response>>.Success(await data.PaginateAsync(request));
    }
}
