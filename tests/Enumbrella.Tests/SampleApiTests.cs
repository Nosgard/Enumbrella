using Microsoft.AspNetCore.Mvc.Testing;

namespace Enumbrella.Tests;

public class SampleApiTests
{
    [Fact]
    public async Task AddEnumDescriptions_SampleApi_BothEnumsListValuesNamesAndDescriptions()
    {
        // Given: the registered sample API, which writes PaymentMethod as camelCase strings
        await using var sampleApi = SampleApi.Start();

        // When: the document is generated
        var document = await SampleApi.Fetch(sampleApi);

        // Then: OrderStatus lists its values, both name lists and its descriptions, and each
        // PaymentMethod string has its C# name and its description at the same position
        TestApi.AssertStatusComponent(document);
        TestApi.AssertEnum(
            TestApi.Schema(document, "PaymentMethod"),
            "[\"card\",\"invoice\",\"bankTransfer\"]",
            "[\"Card\",\"Invoice\",\"BankTransfer\"]",
            "[\"Paid by card\",\"Paid on invoice\",\"Paid by bank transfer\"]");
    }

    [Theory]
    [InlineData("http://localhost/", 200)]
    [InlineData("http://127.0.0.1:8081/", 200)]
    [InlineData("http://[::1]:5080/", 200)]
    [InlineData("http://attacker.invalid/", 400)]
    [InlineData("http://rebind.attacker.invalid:8085/", 400)]
    public async Task Program_RequestHost_AnswersLoopbackOnly(string baseAddress, int expected)
    {
        // Given: the sample API and a client whose requests carry the host of the base address
        await using var sampleApi = SampleApi.Start();
        using var client = sampleApi.CreateClient(
            new WebApplicationFactoryClientOptions { BaseAddress = new Uri(baseAddress) });

        // When: the client requests an order
        using var response = await client.GetAsync(
            "/orders/1", TestContext.Current.CancellationToken);

        // Then: the loopback hosts get 200 and the foreign hosts 400
        Assert.Equal(expected, (int)response.StatusCode);
    }
}
