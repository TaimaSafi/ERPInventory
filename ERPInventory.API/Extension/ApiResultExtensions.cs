using ERPInventory.Domain.Base;
using Microsoft.AspNetCore.Mvc;
using System.Security.Authentication;

namespace ERPInventory.Domain.Base;

public static class ApiResultExtensions
{
    public static JsonResult GetResult<TEntity>(this Result<TEntity> result) =>
        result.Status switch
        {
            ResultStatus.Success => new JsonResult(result.Data),
            ResultStatus.Failed => throw new InternalServerException(result.ErrorMessage),
            ResultStatus.NotFound => throw new NotFoundException(result.ErrorMessage),
            ResultStatus.ValidationError => throw new BadRequestException(result.ErrorMessage),
            ResultStatus.InternalServerError => throw new InternalServerException(result.ErrorMessage),
            _ => throw new InternalServerException(result.ErrorMessage)
        };

    public static StatusCodeResult GetResult(this Result result) =>
        result.Status switch
        {
            ResultStatus.Success => new NoContentResult(),
            ResultStatus.Failed => throw new InternalServerException(result.ErrorMessage),
            ResultStatus.NotFound => throw new NotFoundException(result.ErrorMessage),
            ResultStatus.ValidationError => throw new BadRequestException(result.ErrorMessage),
            ResultStatus.InternalServerError => throw new InternalServerException(result.ErrorMessage),
            ResultStatus.UnAuthenticated => throw new AuthenticationException(result.ErrorMessage),
            _ => throw new InternalServerException(result.ErrorMessage)
        };
}
