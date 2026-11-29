using Enumbrella.Sample;

namespace Enumbrella.Tests;

public class ValidationRuleTests
{
    [Fact]
    public async Task AddEnumDescriptions_RangeOnProperty_ListsEveryValue()
    {
        // Given: OrderStatus only as a property with [Range(1, 2)], in one host with the
        // registration and one without
        await using var registeredHost = await TestApi.Start<RangeResponse>(TestApi.Register);
        await using var unregisteredHost = await TestApi.Start<RangeResponse>(_ => { });

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: the component lists every value with its name and description, and nothing else
        // differs, so the bound stays as the host wrote it
        TestApi.AssertStatusComponent(registered);
        Assert.Equal(
            unregistered.ToJsonString(), TestApi.WithoutAddedKeywords(registered).ToJsonString());
    }

    [Fact]
    public async Task AddEnumDescriptions_ExclusiveRangeOnProperty_ListsEveryValue()
    {
        // Given: OrderStatus only as a property with [Range(1, 2)] and both bounds exclusive, in
        // one host with the registration and one without
        await using var registeredHost =
            await TestApi.Start<ExclusiveRangeResponse>(TestApi.Register);
        await using var unregisteredHost = await TestApi.Start<ExclusiveRangeResponse>(_ => { });

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: the component lists every value with its name and description, and nothing else
        // differs, so the bound stays as the host wrote it
        TestApi.AssertStatusComponent(registered);
        Assert.Equal(
            unregistered.ToJsonString(), TestApi.WithoutAddedKeywords(registered).ToJsonString());
    }

    [Fact]
    public async Task AddEnumDescriptions_AllowedValuesOnProperty_ListsEveryValue()
    {
        // Given: OrderStatus only as a property with [AllowedValues], in one host with the
        // registration and one without
        await using var registeredHost =
            await TestApi.Start<AllowedStatusResponse>(TestApi.Register);
        await using var unregisteredHost = await TestApi.Start<AllowedStatusResponse>(_ => { });

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: the component lists every value with its name and description, and nothing else
        // differs
        TestApi.AssertStatusComponent(registered);
        Assert.Equal(
            unregistered.ToJsonString(), TestApi.WithoutAddedKeywords(registered).ToJsonString());
    }

    [Fact]
    public async Task AddEnumDescriptions_DeniedValuesOnProperty_ListsEveryValue()
    {
        // Given: OrderStatus only as a property with [DeniedValues], in one host with the
        // registration and one without
        await using var registeredHost =
            await TestApi.Start<DeniedStatusResponse>(TestApi.Register);
        await using var unregisteredHost = await TestApi.Start<DeniedStatusResponse>(_ => { });

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: the component lists every value with its name and description, and nothing else
        // differs
        TestApi.AssertStatusComponent(registered);
        Assert.Equal(
            unregistered.ToJsonString(), TestApi.WithoutAddedKeywords(registered).ToJsonString());
    }

    [Theory]
    [InlineData("/status/{status:min(1)}")]
    [InlineData("/status/{status:max(1)}")]
    [InlineData("/status/{status:range(1,2)}")]
    public async Task AddEnumDescriptions_RouteWithBound_ListsEveryValue(string template)
    {
        // Given: OrderStatus only as a path parameter whose constraint sets a bound, in one host
        // with the registration and one without
        await using var registeredHost =
            await TestApi.StartRoute<OrderStatus>(template, TestApi.Register);
        await using var unregisteredHost =
            await TestApi.StartRoute<OrderStatus>(template, _ => { });

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: the component lists every value with its name and description, and nothing else
        // differs, so the bound stays as the host wrote it
        TestApi.AssertStatusComponent(registered);
        Assert.Equal(
            unregistered.ToJsonString(), TestApi.WithoutAddedKeywords(registered).ToJsonString());
    }

    [Fact]
    public async Task AddEnumDescriptions_RangeOnQuery_ListsEveryValue()
    {
        // Given: OrderStatus only as a query parameter with [Range(1, 2)], in one host with the
        // registration and one without
        await using var registeredHost = await TestApi.StartRangeQuery(TestApi.Register);
        await using var unregisteredHost = await TestApi.StartRangeQuery(_ => { });

        // When: both documents are generated
        var registered = await TestApi.Fetch(registeredHost);
        var unregistered = await TestApi.Fetch(unregisteredHost);

        // Then: the component lists every value with its name and description, and nothing else
        // differs, so the bound stays as the host wrote it
        TestApi.AssertStatusComponent(registered);
        Assert.Equal(
            unregistered.ToJsonString(), TestApi.WithoutAddedKeywords(registered).ToJsonString());
    }
}
