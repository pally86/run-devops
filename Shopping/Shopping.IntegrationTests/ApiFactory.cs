using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Shopping.IntegrationTests;

/// <summary>
/// Hosts Shopping.API in memory, pointed at the test MongoDB container and a unique database.
/// </summary>
public sealed class ApiFactory(string connectionString, string databaseName)
    : WebApplicationFactory<Shopping.API.Startup>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        // Added last, so it overrides appsettings*.json.
        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DatabaseSettings:ConnectionString"] = connectionString,
            ["DatabaseSettings:DatabaseName"] = databaseName,
            ["DatabaseSettings:CollectionName"] = "Products",
        }));
    }
}
