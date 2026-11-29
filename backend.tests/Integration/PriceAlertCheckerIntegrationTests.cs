using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using backend.Dtos;
using backend.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Tests.Integration;

public class PriceAlertCheckerIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task Check_AlertHit_SendsOneEmailAndMarksAlertTriggered()
    {
        using var factory = new PortfolioApiFactory();
        factory.Finnhub.Price = 250m;
        using var client = await CreateAuthenticatedClientAsync(factory);
        Assert.Equal(HttpStatusCode.OK, (await CreateAlertAsync(client, "AAPL", 200m, "Above")).StatusCode);

        await RunCheckerAsync(factory);

        var email = Assert.Single(factory.Emails.Sent);
        Assert.Equal("alice@example.com", email.To);
        Assert.Contains("AAPL", email.Subject);

        var alerts = await client.GetFromJsonAsync<List<PriceAlertResult>>(
            "/api/pricealert?symbol=AAPL",
            JsonOptions);
        var alert = Assert.Single(alerts!);
        Assert.NotNull(alert.TriggeredAt);

        // A second tick must not email again: the alert is inactive now.
        await RunCheckerAsync(factory);
        Assert.Single(factory.Emails.Sent);
    }

    [Fact]
    public async Task Check_TargetNotHit_LeavesAlertActiveAndSendsNothing()
    {
        using var factory = new PortfolioApiFactory();
        factory.Finnhub.Price = 100m;
        using var client = await CreateAuthenticatedClientAsync(factory);
        Assert.Equal(HttpStatusCode.OK, (await CreateAlertAsync(client, "AAPL", 200m, "Above")).StatusCode);

        await RunCheckerAsync(factory);

        Assert.Empty(factory.Emails.Sent);

        var alerts = await client.GetFromJsonAsync<List<PriceAlertResult>>(
            "/api/pricealert?symbol=AAPL",
            JsonOptions);
        Assert.Null(Assert.Single(alerts!).TriggeredAt);
    }

    private static async Task RunCheckerAsync(PortfolioApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<PriceAlertChecker>().CheckAsync();
    }

    private static Task<HttpResponseMessage> CreateAlertAsync(
        HttpClient client,
        string symbol,
        decimal targetPrice,
        string direction)
        => client.PostAsJsonAsync("/api/pricealert", new { symbol, targetPrice, direction });

    private static async Task<HttpClient> CreateAuthenticatedClientAsync(PortfolioApiFactory factory)
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("alice", "Secret123", "alice@example.com"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return client;
    }
}
