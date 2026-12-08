using System.Reflection;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using OweMe.Shared.Abstractions.Kernel.Types;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace OweMe.Shared.Infrastructure.Swagger;

internal class StringValueObjectSchemaFilter : ISchemaFilter
{
    public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
    {
        if (schema is not OpenApiSchema openApiSchema)
            return;

        if (!typeof(ValueObject).IsAssignableFrom(context.Type))
            return;

        var acceptedValuesField = context.Type.GetField(
            "AcceptedValues",
            BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);

        if (acceptedValuesField?.GetValue(null) is not IEnumerable<string> acceptedValues)
            return;

        openApiSchema.Type = JsonSchemaType.String;
        openApiSchema.Properties?.Clear();
        openApiSchema.Required?.Clear();
        openApiSchema.AdditionalPropertiesAllowed = true;
        openApiSchema.Enum = acceptedValues
            .Select(v => (JsonNode)JsonValue.Create(v)!)
            .ToList();
    }
}
