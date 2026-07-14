namespace ERPInventory.API.Swagger;

[AttributeUsage(AttributeTargets.Method)]
public sealed class SwaggerOperationDescriptionAttribute(string summary, string description) : Attribute
{
    public string Summary { get; } = summary;
    public string Description { get; } = description;
}
