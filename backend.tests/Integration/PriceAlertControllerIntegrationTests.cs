using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using backend.Dtos;
using backend.Enums;

namespace Backend.Tests.Integration;

public class PriceAlertControllerIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task GetAlerts_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var factory = new PortfolioApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/pricealert?symbol=AAPL");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateAlert_ThenGetAndDelete_KeepsListInSync()
    {
        using var factory = new PortfolioApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory);

        var created = await PostAlertAsync(client, " aapl ", 200m, "Above");
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);

        var alerts = await created.Content.ReadFromJsonAsync<List<PriceAlertResult>>(JsonOptions);
        var alert = Assert.Single(alerts!);
        Assert.Equal(200m, alert.TargetPrice);
        Assert.Equal(AlertCondition.Above, alert.Direction);
        Assert.Null(alert.TriggeredAt);

        var fetched = await client.GetFromJsonAsync<List<PriceAlertResult>>(
            "/api/pricealert?symbol=AAPL",
            JsonOptions);
        Assert.Single(fetched!);

        var deleted = await client.DeleteAsync($"/api/pricealert/{alert.Id}");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);

        var remaining = await deleted.Content.ReadFromJsonAsync<List<PriceAlertResult>>(JsonOptions);
        Assert.Empty(remaining!);
    }

    [Fact]
    public async Task GetAlerts_OnlyReturnsAlertsForRequestedSymbol()
    {
        using var factory = new PortfolioApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory);

        Assert.Equal(HttpStatusCode.OK, (await PostAlertAsync(client, "AAPL", 200m, "Above")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostAlertAsync(client, "MSFT", 400m, "Below")).StatusCode);

        var aapl = await client.GetFromJsonAsync<List<PriceAlertResult>>(
            "/api/pricealert?symbol=AAPL",
            JsonOptions);

        var alert = Assert.Single(aapl!);
        Assert.Equal(200m, alert.TargetPrice);
    }

    [Fact]
    public async Task CreateAlert_WithNonPositiveTargetPrice_ReturnsBadRequest()
    {
        using var factory = new PortfolioApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory);

        var response = await PostAlertAsync(client, "AAPL", 0m, "Above");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "Target price must be greater than zero.",
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task DeleteAlert_BelongingToAnotherUser_ReturnsNotFound()
    {
        using var factory = new PortfolioApiFactory();
        using var alice = await CreateAuthenticatedClientAsync(factory, "alice");
        using var bob = await CreateAuthenticatedClientAsync(factory, "bob");

        var created = await PostAlertAsync(alice, "AAPL", 200m, "Above");
        var alert = Assert.Single((await created.Content.ReadFromJsonAsync<List<PriceAlertResult>>(JsonOptions))!);

        var response = await bob.DeleteAsync($"/api/pricealert/{alert.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "Price alert was not found.",
            await response.Content.ReadAsStringAsync());
    }

    private static async Task<HttpClient> CreateAuthenticatedClientAsync(
        PortfolioApiFactory factory,
        string username = "alice")
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(username, "Secret123", $"{username}@example.com"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return client;
    }

    private static Task<HttpResponseMessage> PostAlertAsync(
        HttpClient client,
        string symbol,
        decimal targetPrice,
        string direction)
    {
        return client.PostAsJsonAsync("/api/pricealert", new
        {
            symbol,
            targetPrice,
            direction
        });
    }
}
