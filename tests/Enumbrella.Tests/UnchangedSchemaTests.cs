using Enumbrella.Sample;
using Microsoft.OpenApi;

namespace Enumbrella.Tests;

public class UnchangedSchemaTests
{
    [Theory]
    [InlineData("/status/{status:alpha}")]
    [InlineData("/status/{status:regex(^p$)}")]
    [InlineData("/status/{status:bool}")]
    [InlineData("/status/{status:guid}")]
    [InlineData("/status/{status:double}")]
    public async Task AddEnumDescriptions_RouteTypeWithoutInteger_MatchesUnregistered(
        string template)
    {
        // Given: OrderStatus first as a path parameter whose constraint sets a type without integer
        await using var registeredHost =
            await TestApi.StartRoute<OrderStatus>(template, TestApi.Register);
        await using var unregisteredHost =
            await TestApi.StartRoute<OrderStatus>(template, _ => { });

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match character for character
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
    }

    [Theory]
    [InlineData(JsonSchemaType.String, "null")]
    [InlineData(JsonSchemaType.String, "[]")]
    [InlineData(JsonSchemaType.Number, "null")]
    [InlineData(JsonSchemaType.Number, "[]")]
    public async Task AddEnumDescriptions_ForeignTypeWithoutInteger_MatchesUnregistered(
        JsonSchemaType type, string entries)
    {
        // Given: a schema transformer that sets type and the value list of OrderStatus before the
        // registration, in one host with the registration and one without
        await using var registeredHost = await TestApi.Start<Order>(TestApi.WithType<OrderStatus>(
            type, TestApi.WithEntries<OrderStatus>(entries, TestApi.Register)));
        await using var unregisteredHost = await TestApi.Start<Order>(TestApi.WithType<OrderStatus>(
            type, TestApi.WithEntries<OrderStatus>(entries, _ => { })));

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match character for character
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task AddEnumDescriptions_StringEnumWithForeignIntegerType_MatchesUnregistered(
        string entries)
    {
        // Given: OrderStatus as strings through the converter in the options, and a schema
        // transformer that sets type integer and the value list before the registration
        await using var registeredHost = await TestApi.Start<Order>(
            TestApi.WithForeignInteger<OrderStatus>(entries, TestApi.Register),
            TestApi.StringEnums);
        await using var unregisteredHost = await TestApi.Start<Order>(
            TestApi.WithForeignInteger<OrderStatus>(entries, _ => { }), TestApi.StringEnums);

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match character for character
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
    }
}
