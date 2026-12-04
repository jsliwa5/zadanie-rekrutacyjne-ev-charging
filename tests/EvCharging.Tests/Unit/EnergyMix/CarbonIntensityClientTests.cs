using System.Net;
using System.Text;
using EvCharging.Modules.EnergyMix.Sync;

namespace EvCharging.Tests.Unit.EnergyMix;

public sealed class CarbonIntensityClientTests
{
    [Fact]
    public async Task GetGenerationMixAsync_FormatsUtcRangeInUrlAndParsesAllFuels()
    {
        Uri? capturedUri = null;
        const string json = """
        {
          "data": [
            {
              "from": "2026-12-04T12:00Z",
              "to": "2026-12-04T12:30Z",
              "generationmix": [
                { "fuel": "Biomass", "perc": 4.5 },
                { "fuel": "coal", "perc": 0.5 },
                { "fuel": "imports", "perc": 2.0 },
                { "fuel": "gas", "perc": 43.0 },
                { "fuel": "NUCLEAR", "perc": 20.0 },
                { "fuel": "hydro", "perc": 1.5 },
                { "fuel": "solar", "perc": 5.5 },
                { "fuel": "wind", "perc": 23.0 }
              ]
            }
          ]
        }
        """;

        using var handler = new StubHttpMessageHandler(request =>
        {
            capturedUri = request.RequestUri;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.carbonintensity.org.uk/")
        };

        var client = new CarbonIntensityClient(httpClient);

        // Pass non-UTC offset to confirm UTC formatting in URL
        var from = new DateTimeOffset(2026, 12, 4, 1, 0, 0, TimeSpan.FromHours(1));
        var to = new DateTimeOffset(2026, 12, 7, 1, 0, 0, TimeSpan.FromHours(1));

        var slots = await client.GetGenerationMixAsync(from, to);

        Assert.Equal("https://api.carbonintensity.org.uk/generation/2026-12-04T00:00Z/2026-12-07T00:00Z", capturedUri?.ToString());

        var slot = Assert.Single(slots);
        Assert.Equal(new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero), slot.FromUtc);
        Assert.Equal(new DateTimeOffset(2026, 12, 4, 12, 30, 0, TimeSpan.Zero), slot.ToUtc);
        Assert.Equal(4.5m, slot.Biomass);
        Assert.Equal(0.5m, slot.Coal);
        Assert.Equal(2.0m, slot.Imports);
        Assert.Equal(43.0m, slot.Gas);
        Assert.Equal(20.0m, slot.Nuclear);
        Assert.Equal(0m, slot.Other); // omitted in payload -> defaults to 0
        Assert.Equal(1.5m, slot.Hydro);
        Assert.Equal(5.5m, slot.Solar);
        Assert.Equal(23.0m, slot.Wind);
        Assert.Equal(54.5m, slot.CleanEnergyPercent);
    }

    [Fact]
    public async Task GetGenerationMixAsync_WhenDataIsEmpty_ReturnsEmptyList()
    {
        using var handler = new StubHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"data": []}""", Encoding.UTF8, "application/json")
            });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.carbonintensity.org.uk/")
        };

        var client = new CarbonIntensityClient(httpClient);

        var slots = await client.GetGenerationMixAsync(
            new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 7, 0, 0, 0, TimeSpan.Zero));

        Assert.Empty(slots);
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}

