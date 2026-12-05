namespace Enumbrella.Tests;

public class DocumentScopeTests
{
    [Fact]
    public async Task AddEnumDescriptions_OneOfTwoDocumentsRegistered_OnlyItsEnumSchemaChanges()
    {
        // Given: a host where v1 has the registration and v2 does not
        await using var host = await TestApi.StartBothDocuments<ScopeResponse>();

        // When: both documents are fetched
        var registered = await TestApi.Fetch(host, "v1");
        var unregistered = await TestApi.Fetch(host, "v2");

        // Then: v1 lists values, names and descriptions, v2 has none of them, and the response
        // type, which is no enum, matches character for character
        TestApi.AssertStatusComponent(registered);
        Assert.Null(TestApi.Schema(unregistered, "OrderStatus")["enum"]);
        Assert.DoesNotContain("\"x-enum", unregistered.ToJsonString(), StringComparison.Ordinal);
        Assert.Equal(
            TestApi.Schema(unregistered, "ScopeResponse").ToJsonString(),
            TestApi.Schema(registered, "ScopeResponse").ToJsonString());
    }

    [Fact]
    public async Task AddEnumDescriptions_ParallelFetches_KeepDocumentsApart()
    {
        // Given: a host where v1 has the registration and v2 does not
        await using var host = await TestApi.StartBothDocuments<ScopeResponse>();

        // When: 20 parallel fetches alternate between v1 and v2
        var fetches = Enumerable.Range(0, 20)
            .Select(index => TestApi.Fetch(host, $"v{index % 2 + 1}"));
        var documents = await Task.WhenAll(fetches);

        // Then: each v1 has its lists and no v2 has an x-enum extension
        Assert.All(documents.Where((_, index) => index % 2 == 0), TestApi.AssertStatusComponent);
        Assert.All(documents.Where((_, index) => index % 2 == 1), document =>
            Assert.DoesNotContain("\"x-enum", document.ToJsonString(), StringComparison.Ordinal));
    }
}
