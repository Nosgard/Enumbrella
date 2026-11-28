using System.Text.Json;
using System.Text.Json.Serialization;
using Enumbrella.Sample;

namespace Enumbrella.Tests;

public class ConverterFailureTests
{
    [Fact]
    public async Task AddEnumDescriptions_ForeignUnreadableEntry_GetsEmptyNameAndDescription()
    {
        // Given: a schema transformer that writes the unreadable "unknown" and the readable 0
        // before the registration
        await using var host = await TestApi.Start<Order>(
            TestApi.RegisterAfterEntries<OrderStatus>("[\"unknown\",0]"));

        // When: the document is generated
        var document = await TestApi.Fetch(host);

        // Then: the unreadable entry gets an empty name and description, the readable one its own
        TestApi.AssertEnum(
            TestApi.Schema(document, "OrderStatus"),
            "[\"unknown\",0]",
            "[\"\",\"Pending\"]",
            "[\"\",\"Waiting for approval\"]");
    }

    [Fact]
    public async Task AddEnumDescriptions_ForeignUndeclaredValue_GetsEmptyNameAndDescription()
    {
        // Given: a schema transformer that writes 0, the undeclared 7 and 1 before the registration
        await using var host =
            await TestApi.Start<Order>(TestApi.RegisterAfterEntries<OrderStatus>("[0,7,1]"));

        // When: the document is generated
        var document = await TestApi.Fetch(host);

        // Then: 7 gets an empty name and description, and 0 and 1 keep their own at their position
        TestApi.AssertEnum(
            TestApi.Schema(document, "OrderStatus"),
            "[0,7,1]",
            "[\"Pending\",\"\",\"Approved\"]",
            "[\"Waiting for approval\",\"\",\"Approved\"]");
    }

    [Fact]
    public async Task AddEnumDescriptions_UnsupportedEntryNextToMember_GetsEmptyName()
    {
        // Given: a schema transformer that writes "text" and 1 into the enum of NumbersOnly before
        // the registration, and its converter throws NotSupportedException on anything but a number
        await using var host = await TestApi.Start<NumbersOnlyResponse>(
            TestApi.RegisterAfterEntries<NumbersOnly>("[\"text\",1]"));

        // When: the document is generated
        var document = await TestApi.Fetch(host);

        // Then: "text" gets an empty name in both lists, 1 the name of its member, and no
        // description list exists
        TestApi.AssertEnum(
            TestApi.Schema(document, "NumbersOnly"), "[\"text\",1]", "[\"\",\"One\"]", null);
    }

    [Fact]
    public async Task AddEnumDescriptions_WriteOnlyConverterWithForeignList_MatchesUnregistered()
    {
        // Given: OrderStatus with a converter that writes numbers and throws
        // NotImplementedException on reading, and a schema transformer that writes [0,1,2] before
        // the registration, in one host with the registration and one without
        await using var registeredHost = await TestApi.Start<Order>(
            TestApi.RegisterAfterEntries<OrderStatus>("[0,1,2]"), UseWriteOnlyConverter);
        await using var unregisteredHost = await TestApi.Start<Order>(
            TestApi.WithEntries<OrderStatus>("[0,1,2]", _ => { }), UseWriteOnlyConverter);

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: both documents arrive and match character for character
        Assert.Equal(unregistered.ToJsonString(), registered.ToJsonString());
    }

    [Fact]
    public async Task AddEnumDescriptions_ConverterThrowingOnOneEntry_GetsEmptyNameAndDescription()
    {
        // Given: OrderStatus with a converter that writes numbers and throws
        // InvalidOperationException only when it reads 2, and a schema transformer that writes
        // [0,1,2] before the registration
        await using var host = await TestApi.Start<Order>(
            TestApi.RegisterAfterEntries<OrderStatus>("[0,1,2]"),
            json => json.Converters.Add(new FailingOnTwoConverter()));

        // When: the document is generated
        var document = await TestApi.Fetch(host);

        // Then: the document arrives, 0 and 1 get the name and description of their member, and 2
        // gets an empty name and description
        TestApi.AssertEnum(
            TestApi.Schema(document, "OrderStatus"),
            "[0,1,2]",
            "[\"Pending\",\"Approved\",\"\"]",
            "[\"Waiting for approval\",\"Approved\",\"\"]");
    }

    private static void UseWriteOnlyConverter(JsonSerializerOptions json)
    {
        json.Converters.Add(new WriteOnlyConverter());
    }

    [JsonConverter(typeof(NumbersOnlyConverter))]
    internal enum NumbersOnly
    {
        One = 1,
    }

    internal sealed record NumbersOnlyResponse(NumbersOnly Value);

    // Reads and writes numbers only, like a converter that rejects text it cannot map.
    private sealed class NumbersOnlyConverter : JsonConverter<NumbersOnly>
    {
        public override NumbersOnly Read(
            ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return reader.TokenType == JsonTokenType.Number
                ? (NumbersOnly)reader.GetInt32()
                : throw new NotSupportedException();
        }

        public override void Write(
            Utf8JsonWriter writer, NumbersOnly value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue((int)value);
        }
    }

    // Writes numbers and throws on reading, enough for an enum the application only sends.
    private sealed class WriteOnlyConverter : JsonConverter<OrderStatus>
    {
        public override OrderStatus Read(
            ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            throw new NotImplementedException();
        }

        public override void Write(
            Utf8JsonWriter writer, OrderStatus value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue((int)value);
        }
    }

    // Reads and writes numbers and fails on 2 with an exception no JSON reader throws.
    private sealed class FailingOnTwoConverter : JsonConverter<OrderStatus>
    {
        public override OrderStatus Read(
            ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var value = reader.GetInt32();

            return value == 2 ? throw new InvalidOperationException() : (OrderStatus)value;
        }

        public override void Write(
            Utf8JsonWriter writer, OrderStatus value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue((int)value);
        }
    }
}
