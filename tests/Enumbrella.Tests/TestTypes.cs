using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Enumbrella.Sample;

namespace Enumbrella.Tests;

internal enum Priority
{
    High = 10,
    Low = 1,
    Medium = 5,
}

internal enum Temperature
{
    Warm = 5,
    Freezing = -10,
    Mild = 0,
    Cold = -1,
}

internal enum Level : byte
{
    Low = 1,
    High = 255,
}

internal enum Distance : long
{
    Near = 1,
    Far = 10_000_000_000,
}

[JsonConverter(typeof(JsonStringEnumConverter))]
internal enum Shade
{
    Light = 1,
    Dark = 2,
}

[Flags]
internal enum Permissions
{
    Read = 1,
    Write = 2,
}

[Flags]
[JsonConverter(typeof(JsonStringEnumConverter))]
internal enum StringPermissions
{
    Read = 1,
    Write = 2,
}

internal sealed record PriorityResponse(Priority Priority);

internal sealed record TemperatureResponse(Temperature Temperature);

internal sealed record LevelResponse(Level Level);

internal sealed record DistanceResponse(Distance Distance);

internal sealed record PermissionsResponse(Permissions Value, Permissions? Optional);

internal sealed record StringPermissionsResponse(StringPermissions Value);

internal sealed record ConvertedPermissionsResponse(
    [property: JsonConverter(typeof(JsonStringEnumConverter))] Permissions Value);

internal sealed record ScopeResponse(OrderStatus Status, OrderStatus? Optional, int? Count);

internal sealed record MixedResponse(OrderStatus Status, OrderStatus? Optional, Shade Shade);

internal sealed record TwoStatusesResponse(OrderStatus First, OrderStatus Second);

internal sealed record RangeResponse([property: Range(1, 2)] OrderStatus Status);

internal sealed record ExclusiveRangeResponse(
    [property: Range(1, 2, MinimumIsExclusive = true, MaximumIsExclusive = true)]
    OrderStatus Status);

internal sealed record NullableStatusResponse(OrderStatus? Status);

internal sealed record AllowedStatusResponse(
    [property: AllowedValues(OrderStatus.Pending, OrderStatus.Approved)] OrderStatus Status);

internal sealed record DeniedStatusResponse(
    [property: DeniedValues(OrderStatus.Rejected)] OrderStatus Status);

internal sealed record NullableFirstResponse(OrderStatus? First, OrderStatus Second);

internal sealed record PlainFirstResponse(OrderStatus First, OrderStatus? Second);

internal sealed record StringPropertyResponse(
    [property: JsonConverter(typeof(JsonStringEnumConverter))] OrderStatus Plain);

internal sealed record NumberPropertyResponse(
    [property: JsonConverter(typeof(JsonNumberEnumConverter<OrderStatus>))] OrderStatus Plain);

internal sealed record NullableStringPropertyResponse(
    [property: JsonConverter(typeof(JsonStringEnumConverter))] OrderStatus? Optional);

internal sealed record StringFirstResponse(
    [property: JsonConverter(typeof(JsonStringEnumConverter))] OrderStatus First,
    OrderStatus Second);

internal sealed record NullableStringFirstResponse(
    [property: JsonConverter(typeof(JsonStringEnumConverter))] OrderStatus? First,
    OrderStatus Second);

internal sealed record NumberFirstResponse(
    OrderStatus First,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] OrderStatus Second);

internal sealed record NoTypeInfoResponse(
    [property: JsonConverter(typeof(JsonStringEnumConverter))] OrderStatus Plain);

internal sealed record ValueResponse<TValue>(TValue Value);

internal enum NoMembers;

[JsonConverter(typeof(JsonStringEnumConverter))]
internal enum NoTexts;

internal sealed record NoMembersResponse(NoMembers Value, NoMembers? Optional);

internal sealed record NoTextsResponse(NoTexts Value, NoTexts? Optional);

[JsonConverter(typeof(JsonNumberEnumConverter<Numbered>))]
internal enum Numbered
{
    One = 1,
    Two = 2,
}

internal sealed record NumberedResponse(Numbered Plain, Numbered? Optional);

internal sealed record GeneratedResponse(OrderStatus Plain, OrderStatus? Optional);

[JsonSerializable(typeof(GeneratedResponse))]
internal sealed partial class GeneratedContext : JsonSerializerContext;
