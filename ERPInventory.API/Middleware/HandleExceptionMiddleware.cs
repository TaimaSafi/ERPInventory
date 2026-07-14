using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;

namespace ERPInventory.Api.Middleware;

public class HandleExceptionMiddleware : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (NotFoundException exception)
        {
            await HandleExceptionAsync(context, HttpStatusCode.NotFound, exception.Message);
        }
        catch (InternalServerException exception)
        {
            await HandleExceptionAsync(context, HttpStatusCode.InternalServerError, exception.Message);
        }
        catch (BadRequestException exception)
        {
            await HandleExceptionAsync(context, HttpStatusCode.BadRequest, exception.Message);
        }
        catch (UnAuthorizedException exception)
        {
            await HandleExceptionAsync(context, HttpStatusCode.Unauthorized, exception.Message);
        }
        catch (ForbiddenException exception)
        {
            await HandleExceptionAsync(context, HttpStatusCode.Forbidden, exception.Message);
        }
        catch (ValidationException exception)
        {
            await HandleExceptionAsync(context, HttpStatusCode.BadRequest, exception.Message);
        }
        catch (Exception)
        {
            await HandleExceptionAsync(context, HttpStatusCode.InternalServerError, "InternalServerError");
        }
    }

    private static async Task HandleExceptionAsync(
        HttpContext context,
        HttpStatusCode statusCode,
        string message)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";

        var response = JsonSerializer.Serialize(new { errorMessage = message });
        await context.Response.WriteAsync(response);
    }
}
