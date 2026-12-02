using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shopping.IntegrationTests;

/// <summary>
/// End-to-end: Shopping.Client (in memory) -> Shopping.API (in memory) -> MongoDB (container).
/// </summary>
[Collection(MongoCollection.Name)]
public sealed class ClientEndToEndTests : IDisposable
{
    private readonly ApiFactory _api;
    private readonly WebApplicationFactory<Shopping.Client.Startup> _client;

    public ClientEndToEndTests(MongoFixture mongo)
    {
        _api = new ApiFactory(mongo.ConnectionString, $"ProductDb_{Guid.NewGuid():N}");
        _client = new WebApplicationFactory<Shopping.Client.Startup>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ShoppingAPIUrl"] = "http://shopping-api/" }));
            builder.ConfigureServices(services =>
                services.AddHttpClient("ShoppingAPIClient")
                    .ConfigurePrimaryHttpMessageHandler(() => _api.Server.CreateHandler()));
        });
        _ = _api.Server; // start the API host before the client uses its handler
    }

    [Fact]
    public async Task HomePage_RendersProductsFromApi()
    {
        var response = await _client.CreateClient().GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("IPhone X", html);
        Assert.Contains("LG G7 ThinQ EndofCourse", html);
    }

    [Fact]
    public async Task PrivacyPage_ReturnsOk()
    {
        var response = await _client.CreateClient().GetAsync("/Home/Privacy");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public void Dispose()
    {
        _client.Dispose();
        _api.Dispose();
    }
}
