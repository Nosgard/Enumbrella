using System.ComponentModel;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Enumbrella.Tests;

public class LargeEnumTests
{
    [Fact]
    public async Task AddEnumDescriptions_EnumWith5000Members_ListsEveryMember()
    {
        // Given: a registered host whose response holds a 5000-member enum with one description
        var responseType = typeof(ValueResponse<>).MakeGenericType(CreateEnum(memberCount: 5000));
        await using var host = await TestApi.Start(responseType, TestApi.Register);

        // When: the document is generated
        var document = await TestApi.Fetch(host);

        // Then: the values, both name lists and the descriptions hold all 5000 members in order
        AssertEveryMember(document, memberCount: 5000);
    }

    private static Type CreateEnum(int memberCount)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("LargeEnums"), AssemblyBuilderAccess.Run);
        var builder = assembly.DefineDynamicModule("LargeEnums")
            .DefineEnum("LargeEnum", TypeAttributes.Public, typeof(int));
        var description = new CustomAttributeBuilder(
            typeof(DescriptionAttribute).GetConstructor([typeof(string)])!, ["First member"]);

        builder.DefineLiteral("Member0", 0).SetCustomAttribute(description);

        for (var value = 1; value < memberCount; value++)
        {
            builder.DefineLiteral($"Member{value}", value);
        }

        return builder.CreateType();
    }

    // Counts the expected entries up from zero, because 5000 of them make an unreadable literal.
    private static void AssertEveryMember(JsonNode document, int memberCount)
    {
        var values = Enumerable.Range(0, memberCount).ToList();
        string[] descriptions = ["First member", .. Enumerable.Repeat("", memberCount - 1)];

        TestApi.AssertEnum(
            TestApi.Schema(document, "LargeEnum"),
            JsonSerializer.Serialize(values),
            JsonSerializer.Serialize(values.Select(value => $"Member{value}")),
            JsonSerializer.Serialize(descriptions));
    }
}
