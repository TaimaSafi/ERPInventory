using System.Linq.Expressions;

namespace ERPInventory.Application.Extensions;

public static class DataExtensions
{
    public static async Task<GetAllDataResponse<TEntity>> PaginateAsync<TEntity>(this IQueryable<TEntity> data,
        PaginationRequest request)
    {
        var count = await data.CountAsync();
        if (count != 0 && request.PageSize != 0)
            data = data.Skip(request.PageSize * request.PageNumber).Take(request.PageSize);

        return new GetAllDataResponse<TEntity>
        {
            Data = count == 0 ? new List<TEntity>() : await data.ToListAsync(),
            PageNumber = request.PageNumber,
            TotalPages = request.PageSize == 0 ? 1 : (count + request.PageSize - 1) / request.PageSize,
            TotalDataCount = count
        };
    }

    public static GetAllDataResponse<TEntity> Paginate<TEntity>(this IEnumerable<TEntity> data,
    PaginationRequest request)
    {
        var count = 0;
        if (data.Any())
        {
            count = data.Count();
            if (request.PageSize != 0)
            {
                data = data.Skip(request.PageSize * request.PageNumber).Take(request.PageSize);
            }
        }

        return new GetAllDataResponse<TEntity>
        {
            Data = data.ToList(),
            PageNumber = request.PageNumber,
            TotalPages = request.PageSize == 0 ? 1 : (count + request.PageSize - 1) / request.PageSize,
            TotalDataCount = count
        };
    }

    public static IOrderedQueryable<TSource> Ordering<TSource, TKey>(this IQueryable<TSource> source, Expression<Func<TSource, TKey>> keySelector, bool isDescending)
    {
        return isDescending ? source.OrderByDescending(keySelector) : source.OrderBy(keySelector);
    }

    public static IOrderedQueryable<TSource> ThenOrderingBy<TSource, TKey>(this IOrderedQueryable<TSource> source, Expression<Func<TSource, TKey>> keySelector, bool isDescending)
    {
        return isDescending ? source.ThenByDescending(keySelector) : source.ThenBy(keySelector);
    }

}

