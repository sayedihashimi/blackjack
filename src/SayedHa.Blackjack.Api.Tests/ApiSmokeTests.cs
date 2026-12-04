using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Text.Json;

namespace SayedHa.Blackjack.Api.Tests;

/// <summary>
/// Starts the API in memory and checks that its endpoints and its OpenAPI document answer.
/// </summary>
public class ApiSmokeTests : IClassFixture<WebApplicationFactory<Program>> {
    private readonly WebApplicationFactory<Program> _factory;

    public ApiSmokeTests(WebApplicationFactory<Program> factory) {
        _factory = factory;
    }

    [Fact]
    public async Task Test_WeatherForecast_ReturnsFiveDays() {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/weatherforecast");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(5, json.RootElement.GetArrayLength());
        foreach (var day in json.RootElement.EnumerateArray()) {
            Assert.True(day.TryGetProperty("date", out _));
            Assert.True(day.TryGetProperty("temperatureC", out _));
            Assert.True(day.TryGetProperty("temperatureF", out _));
            Assert.True(day.TryGetProperty("summary", out _));
        }
    }

    [Fact]
    public async Task Test_GetNewHand_ReturnsOne() {
        using var client = _factory.CreateClient();

        var body = await client.GetStringAsync("/hand/getnewhand");

        Assert.Equal("1", body);
    }

    [Fact]
    public async Task Test_ReceiveCard_ReturnsOk() {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/hand/receivecard");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Test_UnknownRoute_ReturnsNotFound() {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/nothing-here");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Test_OpenApiDocument_ListsEndpoints() {
        // WebApplicationFactory runs the app in the Development environment, where the document is served
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = json.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/weatherforecast", out _));
        Assert.True(paths.TryGetProperty("/hand/getnewhand", out _));
        Assert.True(paths.TryGetProperty("/hand/receivecard", out _));
    }
}
