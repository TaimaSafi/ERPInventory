using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;

namespace ERPInventory.API.Swagger;

public sealed class SwaggerOperationDescriptionFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var description = context.MethodInfo.GetCustomAttribute<SwaggerOperationDescriptionAttribute>();

        if (description is null)
            return;

        operation.Summary = description.Summary;
        operation.Description = description.Description;
    }
}
