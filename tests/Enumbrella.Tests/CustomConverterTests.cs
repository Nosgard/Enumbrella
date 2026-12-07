using System.Text.Json;
using System.Text.Json.Serialization;
using Enumbrella.Sample;

namespace Enumbrella.Tests;

public class CustomConverterTests
{
    [Fact]
    public async Task AddEnumDescriptions_CustomConvertersOnTypeAndInOptions_KeepSharedSchema()
    {
        // Given: enums with a converter on the type and in the options, the latter also nullable
        CountingConverter<ByType>.Reset();
        CountingConverter<ByOptions>.Reset();

        await using var registeredHost = await TestApi.Start<TypeAndOptionsResponse>(
            TestApi.Register, AddOptionsConverter);
        await using var unregisteredHost = await TestApi.Start<TypeAndOptionsResponse>(
            _ => { }, AddOptionsConverter);

        // When: the document is generated with and without the registration
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: ByType and ByOptions are components, both documents match and neither converter ran
        Assert.Contains("ByType", TestApi.Schemas(registered));
        Assert.Contains("ByOptions", TestApi.Schemas(registered));
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
        Assert.Equal(0, CountingConverter<ByType>.Calls);
        Assert.Equal(0, CountingConverter<ByOptions>.Calls);
    }

    [Fact]
    public async Task AddEnumDescriptions_BuiltInNextToCustomConverters_DescribeOnlyDescribedEnums()
    {
        // Given: an integer enum and a string enum next to enums with custom converters
        CountingConverter<ByType>.Reset();
        CountingConverter<ByOptions>.Reset();

        await using var host = await TestApi.Start<ConvertedResponse>(
            TestApi.Register, AddOptionsConverter);

        // When: the document is generated
        var document = await TestApi.Fetch(host);

        // Then: both list their values and both name lists, OrderStatus also its descriptions,
        // Shade has none, ByType and ByOptions stay untouched, and neither custom converter ran
        var names = "[\"Light\",\"Dark\"]";

        TestApi.AssertStatusComponent(document);
        TestApi.AssertEnum(TestApi.Schema(document, "Shade"), names, names, null);
        TestApi.AssertUntouched(document, "ByType", "ByOptions");
        Assert.Equal(0, CountingConverter<ByType>.Calls);
        Assert.Equal(0, CountingConverter<ByOptions>.Calls);
    }

    [Fact]
    public async Task AddEnumDescriptions_CustomConvertersOnProperties_KeepSharedSchema()
    {
        // Given: an OrderStatus and an OrderStatus? property, both with a custom converter
        CountingConverter<OrderStatus>.Reset();

        await using var registeredHost =
            await TestApi.Start<PropertyConvertedResponse>(TestApi.Register);
        await using var unregisteredHost = await TestApi.Start<PropertyConvertedResponse>(_ => { });

        // When: the document is generated with and without the registration
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: OrderStatus is a component, both documents match and the converter never ran
        Assert.Contains("OrderStatus", TestApi.Schemas(registered));
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
        Assert.Equal(0, CountingConverter<OrderStatus>.Calls);
    }

    [Fact]
    public async Task AddEnumDescriptions_CustomConvertersOnProperties_KeepInlineSchema()
    {
        // Given: the same properties in a host that keeps enums inline
        CountingConverter<OrderStatus>.Reset();

        await using var registeredHost =
            await TestApi.StartInlineEnums<PropertyConvertedResponse>(TestApi.Register);
        await using var unregisteredHost =
            await TestApi.StartInlineEnums<PropertyConvertedResponse>(_ => { });

        // When: the document is generated with and without the registration
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: OrderStatus is no component, both documents match and the converter never ran
        Assert.DoesNotContain("OrderStatus", TestApi.Schemas(registered));
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
        Assert.Equal(0, CountingConverter<OrderStatus>.Calls);
    }

    [Fact]
    public async Task AddEnumDescriptions_NullableEnumWithCustomConverter_KeepsSharedSchema()
    {
        // Given: a nullable enum whose type carries a custom converter
        CountingConverter<ByType>.Reset();

        await using var registeredHost =
            await TestApi.Start<NullableConvertedResponse>(TestApi.Register);
        await using var unregisteredHost = await TestApi.Start<NullableConvertedResponse>(_ => { });

        // When: the document is generated with and without the registration
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: ByType is a component, both documents match and the converter never ran
        Assert.Contains("ByType", TestApi.Schemas(registered));
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
        Assert.Equal(0, CountingConverter<ByType>.Calls);
    }

    [Fact]
    public async Task AddEnumDescriptions_NullableEnumWithCustomConverter_KeepsInlineSchema()
    {
        // Given: the same nullable enum in a host that keeps enums inline
        CountingConverter<ByType>.Reset();

        await using var registeredHost =
            await TestApi.StartInlineEnums<NullableConvertedResponse>(TestApi.Register);
        await using var unregisteredHost =
            await TestApi.StartInlineEnums<NullableConvertedResponse>(_ => { });

        // When: the document is generated with and without the registration
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: ByType is no component, both documents match and the converter never ran
        Assert.DoesNotContain("ByType", TestApi.Schemas(registered));
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
        Assert.Equal(0, CountingConverter<ByType>.Calls);
    }

    [Fact]
    public async Task AddEnumDescriptions_CustomConvertersOnTypeAndInOptions_KeepInlineSchema()
    {
        // Given: inline enums with converters on the type and in the options, one also nullable
        CountingConverter<ByType>.Reset();
        CountingConverter<ByOptions>.Reset();

        await using var registeredHost = await TestApi.StartInlineEnums<TypeAndOptionsResponse>(
            TestApi.Register, AddOptionsConverter);
        await using var unregisteredHost = await TestApi.StartInlineEnums<TypeAndOptionsResponse>(
            _ => { }, AddOptionsConverter);

        // When: the document is generated with and without the registration
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: ByType and ByOptions are no components, both documents match and no converter ran
        Assert.DoesNotContain("ByType", TestApi.Schemas(registered));
        Assert.DoesNotContain("ByOptions", TestApi.Schemas(registered));
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
        Assert.Equal(0, CountingConverter<ByType>.Calls);
        Assert.Equal(0, CountingConverter<ByOptions>.Calls);
    }

    [Theory]
    [InlineData("/status/{status:int}", "null")]
    [InlineData("/status/{status:int}", "[]")]
    [InlineData("/status/{status:long}", "null")]
    [InlineData("/status/{status:long}", "[]")]
    public async Task AddEnumDescriptions_ByTypeBehindIntegerRoute_MatchesUnregistered(
        string template, string entries)
    {
        // Given: ByType with a custom converter on the type as a path parameter typed integer by
        // the route, a value list from a schema transformer, with and without the registration
        CountingConverter<ByType>.Reset();

        await using var registeredHost = await TestApi.StartRoute<ByType>(
            template, TestApi.WithEntries<ByType>(entries, TestApi.Register));
        await using var unregisteredHost = await TestApi.StartRoute<ByType>(
            template, TestApi.WithEntries<ByType>(entries, _ => { }));

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match and the converter never ran
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
        Assert.Equal(0, CountingConverter<ByType>.Calls);
    }

    [Theory]
    [InlineData("/status/{status:int}", "null")]
    [InlineData("/status/{status:int}", "[]")]
    [InlineData("/status/{status:long}", "null")]
    [InlineData("/status/{status:long}", "[]")]
    public async Task AddEnumDescriptions_ByOptionsBehindIntegerRoute_MatchesUnregistered(
        string template, string entries)
    {
        // Given: ByOptions with a custom converter in the options as a path parameter typed
        // integer by the route, a value list from a schema transformer
        CountingConverter<ByOptions>.Reset();

        await using var registeredHost = await TestApi.StartRoute<ByOptions>(
            template,
            TestApi.WithEntries<ByOptions>(entries, TestApi.Register),
            AddOptionsConverter);
        await using var unregisteredHost = await TestApi.StartRoute<ByOptions>(
            template,
            TestApi.WithEntries<ByOptions>(entries, _ => { }),
            AddOptionsConverter);

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match and the converter never ran
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
        Assert.Equal(0, CountingConverter<ByOptions>.Calls);
    }

    [Theory]
    [InlineData("/status/{status:int}", "null")]
    [InlineData("/status/{status:int}", "[]")]
    [InlineData("/status/{status:long}", "null")]
    [InlineData("/status/{status:long}", "[]")]
    public async Task AddEnumDescriptions_NullableByTypeBehindIntegerRoute_MatchesUnregistered(
        string template, string entries)
    {
        // Given: ByType? with a custom converter on the type as a path parameter typed integer by
        // the route, a value list from a schema transformer, with and without the registration
        CountingConverter<ByType>.Reset();

        await using var registeredHost = await TestApi.StartRoute<ByType?>(
            template, TestApi.WithEntries<ByType?>(entries, TestApi.Register));
        await using var unregisteredHost = await TestApi.StartRoute<ByType?>(
            template, TestApi.WithEntries<ByType?>(entries, _ => { }));

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match and the converter never ran
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
        Assert.Equal(0, CountingConverter<ByType>.Calls);
    }

    [Theory]
    [InlineData("/status/{status:int}", "null")]
    [InlineData("/status/{status:int}", "[]")]
    [InlineData("/status/{status:long}", "null")]
    [InlineData("/status/{status:long}", "[]")]
    public async Task AddEnumDescriptions_NullableByOptionsBehindIntegerRoute_MatchesUnregistered(
        string template, string entries)
    {
        // Given: ByOptions? with a custom converter in the options as a path parameter typed
        // integer by the route, a value list from a schema transformer
        CountingConverter<ByOptions>.Reset();

        await using var registeredHost = await TestApi.StartRoute<ByOptions?>(
            template,
            TestApi.WithEntries<ByOptions?>(entries, TestApi.Register),
            AddOptionsConverter);
        await using var unregisteredHost = await TestApi.StartRoute<ByOptions?>(
            template,
            TestApi.WithEntries<ByOptions?>(entries, _ => { }),
            AddOptionsConverter);

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match and the converter never ran
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
        Assert.Equal(0, CountingConverter<ByOptions>.Calls);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task AddEnumDescriptions_ByTypeAndByOptionsBehindForeignInteger_MatchUnregistered(
        string entries)
    {
        // Given: ByType, ByOptions and ByOptions? with custom converters behind a foreign integer
        CountingConverter<ByType>.Reset();
        CountingConverter<ByOptions>.Reset();

        await using var registeredHost = await TestApi.Start<TypeAndOptionsResponse>(
            TestApi.WithForeignInteger<ByType>(entries, TestApi.WithForeignInteger<ByOptions>(
                entries, TestApi.WithForeignInteger<ByOptions?>(entries, TestApi.Register))),
            AddOptionsConverter);
        await using var unregisteredHost = await TestApi.Start<TypeAndOptionsResponse>(
            TestApi.WithForeignInteger<ByType>(entries, TestApi.WithForeignInteger<ByOptions>(
                entries, TestApi.WithForeignInteger<ByOptions?>(entries, _ => { }))),
            AddOptionsConverter);

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match and neither converter ran
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
        Assert.Equal((0, 0), (CountingConverter<ByType>.Calls, CountingConverter<ByOptions>.Calls));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task AddEnumDescriptions_NullableByTypeBehindForeignInteger_MatchesUnregistered(
        string entries)
    {
        // Given: ByType? with a custom converter on the type, a schema transformer that sets
        // type integer and the value list on it, with and without the registration
        CountingConverter<ByType>.Reset();

        await using var registeredHost = await TestApi.Start<NullableConvertedResponse>(
            TestApi.WithForeignInteger<ByType?>(entries, TestApi.Register));
        await using var unregisteredHost = await TestApi.Start<NullableConvertedResponse>(
            TestApi.WithForeignInteger<ByType?>(entries, _ => { }));

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match and the converter never ran
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
        Assert.Equal(0, CountingConverter<ByType>.Calls);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task AddEnumDescriptions_PropertyConvertersBehindForeignInteger_MatchUnregistered(
        string entries)
    {
        // Given: OrderStatus and OrderStatus? properties with a custom converter, a schema
        // transformer that sets type integer and the value list on each
        CountingConverter<OrderStatus>.Reset();

        await using var registeredHost = await TestApi.Start<PropertyConvertedResponse>(
            TestApi.WithForeignInteger<OrderStatus>(
                entries, TestApi.WithForeignInteger<OrderStatus?>(entries, TestApi.Register)));
        await using var unregisteredHost = await TestApi.Start<PropertyConvertedResponse>(
            TestApi.WithForeignInteger<OrderStatus>(
                entries, TestApi.WithForeignInteger<OrderStatus?>(entries, _ => { })));

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents match and the converter never ran
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
        Assert.Equal(0, CountingConverter<OrderStatus>.Calls);
    }

    [Fact]
    public async Task AddEnumDescriptions_NumberEnumConverterOnType_ListsNamesAtEachValue()
    {
        // Given: Numbered with JsonNumberEnumConverter on its type, as a plain and a nullable
        // property that stay inline
        await using var host = await TestApi.StartInlineEnums<NumberedResponse>(TestApi.Register);

        // When: the document is generated
        var document = await TestApi.Fetch(host);

        // Then: both properties list values and both name lists, the nullable one with null, and
        // no description list exists
        TestApi.AssertEnum(
            TestApi.Property(document, "NumberedResponse", "plain"),
            "[1,2]",
            "[\"One\",\"Two\"]",
            null);
        TestApi.AssertEnum(
            TestApi.Property(document, "NumberedResponse", "optional"),
            "[1,2,null]",
            "[\"One\",\"Two\",\"\"]",
            null);
    }

    [Fact]
    public async Task AddEnumDescriptions_FactoryWithBuiltInConverter_ListsNamesAtEachValue()
    {
        // Given: a converter factory in the options that hands out the built-in number converter
        // for ByFactory, as a plain and a nullable property that stay inline
        await using var host = await TestApi.StartInlineEnums<FactoryResponse>(
            TestApi.Register, json => json.Converters.Add(new NumberFactory()));

        // When: the document is generated
        var document = await TestApi.Fetch(host);

        // Then: both properties list values and both name lists, the nullable one with null, and
        // no description list exists
        TestApi.AssertEnum(
            TestApi.Property(document, "FactoryResponse", "plain"),
            "[1,2]",
            "[\"One\",\"Two\"]",
            null);
        TestApi.AssertEnum(
            TestApi.Property(document, "FactoryResponse", "optional"),
            "[1,2,null]",
            "[\"One\",\"Two\",\"\"]",
            null);
    }

    [Fact]
    public async Task AddEnumDescriptions_SourceGeneratedTypeInfo_ListsNamesAtEachValue()
    {
        // Given: JSON metadata from the source generator ahead of the reflection resolver, for a
        // plain and a nullable OrderStatus property that stay inline
        await using var host = await TestApi.StartInlineEnums<GeneratedResponse>(
            TestApi.Register,
            json => json.TypeInfoResolverChain.Insert(0, GeneratedContext.Default));

        // When: the document is generated
        var document = await TestApi.Fetch(host);

        // Then: both properties list values, names and descriptions, the nullable one with null
        TestApi.AssertEnum(
            TestApi.Property(document, "GeneratedResponse", "plain"),
            "[0,1,2]",
            "[\"Pending\",\"Approved\",\"Rejected\"]",
            "[\"Waiting for approval\",\"Approved\",\"Not approved\"]");
        TestApi.AssertEnum(
            TestApi.Property(document, "GeneratedResponse", "optional"),
            "[0,1,2,null]",
            "[\"Pending\",\"Approved\",\"Rejected\",\"\"]",
            "[\"Waiting for approval\",\"Approved\",\"Not approved\",\"\"]");
    }

    [Fact]
    public async Task AddEnumDescriptions_CustomConverterWithForeignList_ReadsNamesWithConverter()
    {
        // Given: a custom converter in the options that writes OrderStatus as letters, and a
        // schema transformer that writes the letters as value list before the registration
        LetterConverter.Reset();

        await using var host = await TestApi.Start<Order>(
            TestApi.RegisterAfterEntries<OrderStatus>("[\"P\",\"A\",\"R\"]"),
            json => json.Converters.Add(new LetterConverter()));

        // When: the document is generated
        var document = await TestApi.Fetch(host);

        // Then: each letter gets the name and description of its member, read by the converter
        TestApi.AssertEnum(
            TestApi.Schema(document, "OrderStatus"),
            "[\"P\",\"A\",\"R\"]",
            "[\"Pending\",\"Approved\",\"Rejected\"]",
            "[\"Waiting for approval\",\"Approved\",\"Not approved\"]");
        Assert.True(LetterConverter.Calls > 0);
    }

    private static void AddOptionsConverter(JsonSerializerOptions options)
    {
        options.Converters.Add(new CountingConverter<ByOptions>());
    }

    [JsonConverter(typeof(CountingConverter<ByType>))]
    private enum ByType
    {
        One = 1,
    }

    private enum ByOptions
    {
        One = 1,
    }

    private sealed record ConvertedResponse(
        ByType ByType, ByOptions ByOptions, ByOptions? Optional, OrderStatus Status, Shade Shade);

    private sealed record PropertyConvertedResponse(
        [property: JsonConverter(typeof(CountingConverter<OrderStatus>))] OrderStatus Plain,
        [property: JsonConverter(typeof(CountingConverter<OrderStatus>))] OrderStatus? Optional);

    private sealed record NullableConvertedResponse(ByType? Value);

    private sealed record TypeAndOptionsResponse(
        ByType ByType, ByOptions ByOptions, ByOptions? Optional);

    private enum ByFactory
    {
        One = 1,
        Two = 2,
    }

    private sealed record FactoryResponse(ByFactory Plain, ByFactory? Optional);

    // Counts every call and throws, so a test sees both a call and a failing document.
    private sealed class CountingConverter<TEnum> : JsonConverter<TEnum>
        where TEnum : struct, Enum
    {
        public static int Calls { get; private set; }

        public static void Reset()
        {
            Calls = 0;
        }

        public override TEnum Read(
            ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            Calls++;
            throw new NotImplementedException();
        }

        public override void Write(
            Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
        {
            Calls++;
            throw new NotImplementedException();
        }
    }

    // Hands out the built-in number converter, as a factory of an application might.
    private sealed class NumberFactory : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert)
        {
            return typeToConvert == typeof(ByFactory);
        }

        public override JsonConverter? CreateConverter(
            Type typeToConvert, JsonSerializerOptions options)
        {
            return new JsonNumberEnumConverter<ByFactory>().CreateConverter(typeToConvert, options);
        }
    }

    // Writes and reads OrderStatus as its first letter and counts every read.
    private sealed class LetterConverter : JsonConverter<OrderStatus>
    {
        public static int Calls { get; private set; }

        public static void Reset()
        {
            Calls = 0;
        }

        public override OrderStatus Read(
            ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            Calls++;

            return reader.GetString() switch
            {
                "P" => OrderStatus.Pending,
                "A" => OrderStatus.Approved,
                _ => OrderStatus.Rejected,
            };
        }

        public override void Write(
            Utf8JsonWriter writer, OrderStatus value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString()[..1]);
        }
    }
}
