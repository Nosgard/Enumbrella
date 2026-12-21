using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Member = (string Name, string Description);

namespace Enumbrella;

// Writes the value list, the member names and, when any member carries [Description], the
// descriptions of an enum into its schema. Only its type, value list and converter decide.
// Has no fields that change, keeps nothing beyond the request and writes only into its document.
internal sealed class EnumSchemaTransformer : IOpenApiSchemaTransformer
{
    private const string VarNamesExtension = "x-enum-varnames";
    private const string EnumNamesExtension = "x-enumNames";
    private const string DescriptionsExtension = "x-enum-descriptions";
    private static readonly Member NoMember = ("", "");

    // A combination of flags has no member name. The type and the value list are checked before
    // ResolveTypeInfo, so a schema that stays as it is costs no copy of the options.
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;
        var enumType = Nullable.GetUnderlyingType(type) ?? type;

        if (!enumType.IsEnum
            || enumType.IsDefined(typeof(FlagsAttribute), false)
            || (!HasValues(schema) && !AllowsInteger(schema)))
        {
            return Task.CompletedTask;
        }

        var typeInfo = ResolveTypeInfo(context);

        if (typeInfo is null)
        {
            return Task.CompletedTask;
        }

        DescribeValues(schema, typeInfo, enumType);

        return Task.CompletedTask;
    }

    // An empty list, as another transformer may write it, counts as missing.
    private static bool HasValues(OpenApiSchema schema)
    {
        return schema.Enum is { Count: > 0 };
    }

    // A route constraint such as alpha or another transformer can give the schema a type other than
    // integer, and only an integer schema takes the filled-in values.
    private static bool AllowsInteger(OpenApiSchema schema)
    {
        return schema.Type?.HasFlag(JsonSchemaType.Integer) == true;
    }

    // A converter on the property decides how its values read and write. It goes into a copy of
    // the options, so the application's options stay as they are. Null when that copy has no type
    // info for the enum; the schema then stays as it is.
    private static JsonTypeInfo? ResolveTypeInfo(OpenApiSchemaTransformerContext context)
    {
        var converter = context.JsonPropertyInfo?.CustomConverter;

        if (converter is null)
        {
            return context.JsonTypeInfo;
        }

        var options = new JsonSerializerOptions(context.JsonTypeInfo.Options);
        options.Converters.Insert(0, converter);

        try
        {
            return options.GetTypeInfo(context.JsonTypeInfo.Type);
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    private static void DescribeValues(OpenApiSchema schema, JsonTypeInfo typeInfo, Type enumType)
    {
        var (membersByValue, hasDescriptions) = MapMembersByValue(enumType);
        var values = ValuesOf(schema, typeInfo, membersByValue.Keys);

        if (values is null)
        {
            return;
        }

        var members = values.Select(value => MemberOf(value, typeInfo, membersByValue)).ToList();

        if (members.All(member => member == NoMember))
        {
            return;
        }

        schema.Enum = values;
        WriteLists(schema, members, hasDescriptions);
    }

    // The value list on the schema, else the values to fill in; null keeps the schema.
    private static IList<JsonNode>? ValuesOf(
        OpenApiSchema schema, JsonTypeInfo typeInfo, IEnumerable<object> memberValues)
    {
        if (HasValues(schema))
        {
            return schema.Enum;
        }

        if (HasCustomConverter(typeInfo))
        {
            return null;
        }

        var appendNull = schema.Type?.HasFlag(JsonSchemaType.Null) == true;

        return SerializeSortedValues(memberValues, typeInfo, appendNull);
    }

    // The exporter has no schema for a custom converter and returns true; it runs no converter.
    private static bool HasCustomConverter(JsonTypeInfo typeInfo)
    {
        var schema = JsonSchemaExporter.GetJsonSchemaAsNode(typeInfo);

        return schema.GetValueKind() == JsonValueKind.True;
    }

    // The description list depends on the attribute on any member, also on a later one that
    // shares its value with an earlier member and so never shows its own description.
    private static (Dictionary<object, Member> MembersByValue, bool HasDescriptions)
        MapMembersByValue(Type enumType)
    {
        var membersByValue = new Dictionary<object, Member>();
        var hasDescriptions = false;

        // GetFields returns fields in metadata order since .NET 7, and the C# compiler emits enum
        // members in declaration order, so TryAdd keeps the first declared member of each value.
        foreach (var field in GetEnumFields(enumType))
        {
            var description = DescriptionOf(field);
            var value = Enum.ToObject(enumType, field.GetRawConstantValue()!);

            hasDescriptions |= description is not null;
            membersByValue.TryAdd(value, (field.Name, description ?? ""));
        }

        return (membersByValue, hasDescriptions);

        [UnconditionalSuppressMessage("Trimming", "IL2070",
            Justification = "The trimmer keeps all fields of an enum type, including static ones.")]
        static FieldInfo[] GetEnumFields(Type type) =>
            type.GetFields(BindingFlags.Public | BindingFlags.Static);
    }

    // The exact DescriptionAttribute wins, else a single derived one; several derived ones give
    // an empty text. Null means the field carries no description attribute at all.
    private static string? DescriptionOf(FieldInfo field)
    {
        var attributes = field.GetCustomAttributes<DescriptionAttribute>().ToArray();

        if (attributes.Length == 0)
        {
            return null;
        }

        var exact = attributes.FirstOrDefault(
            attribute => attribute.GetType() == typeof(DescriptionAttribute));
        var chosen = exact ?? (attributes.Length == 1 ? attributes[0] : null);

        return chosen?.Description ?? "";
    }

    // Null when a value is not written as a JSON number, which the integer type needs.
    private static List<JsonNode>? SerializeSortedValues(
        IEnumerable<object> values, JsonTypeInfo typeInfo, bool appendNull)
    {
        var nodes = values.Order()
            .Select(value => JsonSerializer.SerializeToNode(value, typeInfo)!)
            .ToList();

        if (nodes.Any(node => node.GetValueKind() != JsonValueKind.Number))
        {
            return null;
        }

        return appendNull ? [.. nodes, null!] : nodes;
    }

    // Reading runs the converter of the application on an entry it may not know, so whatever it
    // throws only leaves this entry without a name.
    private static Member MemberOf(
        JsonNode? entry, JsonTypeInfo typeInfo, Dictionary<object, Member> membersByValue)
    {
        if (entry is null)
        {
            return NoMember;
        }

        object? value;

        try
        {
            value = JsonSerializer.Deserialize(entry, typeInfo);
        }
        catch (Exception)
        {
            return NoMember;
        }

        return value is null ? NoMember : membersByValue.GetValueOrDefault(value, NoMember);
    }

    private static void WriteLists(
        OpenApiSchema schema, List<Member> members, bool hasDescriptions)
    {
        var names = members.Select(member => member.Name).ToList();

        schema.Extensions ??= new Dictionary<string, IOpenApiExtension>();
        schema.Extensions[VarNamesExtension] = new JsonNodeExtension(ToJsonArray(names));
        schema.Extensions[EnumNamesExtension] = new JsonNodeExtension(ToJsonArray(names));

        if (hasDescriptions)
        {
            var descriptions = ToJsonArray(members.Select(member => member.Description));
            schema.Extensions[DescriptionsExtension] = new JsonNodeExtension(descriptions);
        }
    }

    private static JsonArray ToJsonArray(IEnumerable<string> texts)
    {
        return new JsonArray(texts.Select(text => (JsonNode?)JsonValue.Create(text)).ToArray());
    }
}
