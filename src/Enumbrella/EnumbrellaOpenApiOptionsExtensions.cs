using Microsoft.AspNetCore.OpenApi;

namespace Enumbrella;

/// <summary>Registers the enum schema transformer on the OpenAPI options of one document.</summary>
public static class EnumbrellaOpenApiOptionsExtensions
{
    /// <summary>
    /// Adds the value list, the member names (<c>x-enum-varnames</c>, <c>x-enumNames</c>) and,
    /// when a member carries <see cref="System.ComponentModel.DescriptionAttribute"/>, the member
    /// descriptions to the enum schemas of the document these options belong to. A schema stays
    /// unchanged when its enum has <see cref="FlagsAttribute"/>, when no entry of its value list
    /// names a member and when the JSON options have no type info for the enum once they carry
    /// the converter of its property. Without a value list, or with an empty one, it also stays
    /// unchanged when its type lacks <c>integer</c>, when the enum has a custom converter and
    /// when a value would not be written as a JSON number.
    /// </summary>
    /// <param name="options">The options passed by <c>AddOpenApi</c>.</param>
    /// <returns>The same <paramref name="options"/> for further calls.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="options"/> is <see langword="null"/>.
    /// </exception>
    public static OpenApiOptions AddEnumDescriptions(this OpenApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.AddSchemaTransformer(new EnumSchemaTransformer());

        return options;
    }
}
