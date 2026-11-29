using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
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

    [Fact]
    public async Task AddEnumDescriptions_EnumWithoutMembers_MatchesUnregistered()
    {
        // Given: an integer enum without members as a property, with and without the registration
        await using var registeredHost = await TestApi.Start<NoMembersResponse>(TestApi.Register);
        await using var unregisteredHost = await TestApi.Start<NoMembersResponse>(_ => { });

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match character for character
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
    }

    [Fact]
    public async Task AddEnumDescriptions_InlineIntegerEnumWithoutMembers_MatchesUnregistered()
    {
        // Given: an integer enum without members, also nullable, as properties that stay inline,
        // in one host with the registration and one without
        await using var registeredHost =
            await TestApi.StartInlineEnums<NoMembersResponse>(TestApi.Register);
        await using var unregisteredHost =
            await TestApi.StartInlineEnums<NoMembersResponse>(_ => { });

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match character for character
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
    }

    [Fact]
    public async Task AddEnumDescriptions_InlineStringEnumWithoutMembers_MatchesUnregistered()
    {
        // Given: a string enum without members, also nullable, as properties that stay inline, in
        // one host with the registration and one without
        await using var registeredHost =
            await TestApi.StartInlineEnums<NoTextsResponse>(TestApi.Register);
        await using var unregisteredHost =
            await TestApi.StartInlineEnums<NoTextsResponse>(_ => { });

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match character for character
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
    }

    [Theory]
    [InlineData("[7,8]")]
    [InlineData("[\"Pending\",\"Approved\",\"Rejected\"]")]
    public async Task AddEnumDescriptions_ForeignListWithoutMember_MatchesUnregistered(
        string entries)
    {
        // Given: a schema transformer that writes a value list in which no entry reads as a member
        // of OrderStatus, with and without the registration after it
        await using var registeredHost =
            await TestApi.Start<Order>(TestApi.RegisterAfterEntries<OrderStatus>(entries));
        await using var unregisteredHost =
            await TestApi.Start<Order>(TestApi.WithEntries<OrderStatus>(entries, _ => { }));

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match character for character
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
    }

    [Theory]
    [InlineData("[null]")]
    [InlineData("[7,8,null]")]
    public async Task AddEnumDescriptions_InlineNullableListWithoutMember_MatchesUnregistered(
        string entries)
    {
        // Given: OrderStatus? inline, and a schema transformer that writes a value list in which
        // no entry reads as a member, with and without the registration after it
        await using var registeredHost = await TestApi.StartInlineEnums<NullableStatusResponse>(
            TestApi.RegisterAfterEntries<OrderStatus?>(entries));
        await using var unregisteredHost = await TestApi.StartInlineEnums<NullableStatusResponse>(
            TestApi.WithEntries<OrderStatus?>(entries, _ => { }));

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match character for character
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
    }

    [Fact]
    public async Task AddEnumDescriptions_ForeignEmptyListOnStringEnum_MatchesUnregistered()
    {
        // Given: the string enum Shade, and a schema transformer that writes an empty value list
        // into it, with and without the registration after it
        await using var registeredHost = await TestApi.Start<ValueResponse<Shade>>(
            TestApi.RegisterAfterEntries<Shade>("[]"));
        await using var unregisteredHost = await TestApi.Start<ValueResponse<Shade>>(
            TestApi.WithEntries<Shade>("[]", _ => { }));

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match character for character
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
    }

    [Fact]
    public async Task AddEnumDescriptions_NoTypeInfoWithPropertyConverter_MatchesUnregistered()
    {
        // Given: OrderStatus with a string converter on its property, and a resolver that has no
        // type info for OrderStatus once the options carry one converter more, as the copy for the
        // property's converter does, in one host with the registration and one without
        await using var registeredHost =
            await TestApi.Start<NoTypeInfoResponse>(TestApi.Register, RefuseExtraConverter);
        await using var unregisteredHost =
            await TestApi.Start<NoTypeInfoResponse>(_ => { }, RefuseExtraConverter);

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match character for character
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
    }

    private static void RefuseExtraConverter(JsonSerializerOptions json)
    {
        json.TypeInfoResolver = new ConverterCountResolver(json.Converters.Count);
    }

    // Has no type info for OrderStatus in options that carry more converters than allowed.
    private sealed class ConverterCountResolver(int allowed) : IJsonTypeInfoResolver
    {
        private static readonly DefaultJsonTypeInfoResolver Defaults = new();

        public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options)
        {
            return type == typeof(OrderStatus) && options.Converters.Count > allowed
                ? null
                : Defaults.GetTypeInfo(type, options);
        }
    }
}
