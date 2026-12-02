using System.Net;
using System.Net.Http.Json;
using MongoDB.Driver;
using Shopping.API.Models;

namespace Shopping.IntegrationTests;

[Collection(MongoCollection.Name)]
public class ProductApiTests(MongoFixture mongo)
{
    private ApiFactory CreateFactory(string databaseName) => new(mongo.ConnectionString, databaseName);

    private static string NewDbName() => $"ProductDb_{Guid.NewGuid():N}";

    [Fact]
    public async Task GetProducts_EmptyDatabase_SeedsAndReturnsSixProducts()
    {
        using var factory = CreateFactory(NewDbName());
        var client = factory.CreateClient();

        var response = await client.GetAsync("/product");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var products = await response.Content.ReadFromJsonAsync<List<Product>>();
        Assert.NotNull(products);
        Assert.Equal(6, products.Count);
        Assert.Contains(products, p => p.Name == "IPhone X" && p.Price == 950.00M);
        Assert.All(products, p => Assert.False(string.IsNullOrEmpty(p.Id)));
    }

    [Fact]
    public async Task GetProducts_CalledTwice_DoesNotSeedDuplicates()
    {
        using var factory = CreateFactory(NewDbName());
        var client = factory.CreateClient();

        await client.GetAsync("/product");
        var products = await client.GetFromJsonAsync<List<Product>>("/product");

        Assert.Equal(6, products!.Count);
    }

    [Fact]
    public async Task GetProducts_ExistingData_ReturnsDataFromDatabaseWithoutSeeding()
    {
        var dbName = NewDbName();
        var collection = new MongoClient(mongo.ConnectionString)
            .GetDatabase(dbName)
            .GetCollection<Product>("Products");
        await collection.InsertOneAsync(new Product
        {
            Name = "Test Product",
            Category = "Test",
            Description = "Inserted by integration test",
            ImageFile = "test.png",
            Price = 1.23M
        });

        using var factory = CreateFactory(dbName);
        var products = await factory.CreateClient().GetFromJsonAsync<List<Product>>("/product");

        var product = Assert.Single(products!);
        Assert.Equal("Test Product", product.Name);
        Assert.Equal(1.23M, product.Price);
    }

    [Fact]
    public async Task Swagger_InDevelopment_IsAvailable()
    {
        using var factory = CreateFactory(NewDbName());

        var response = await factory.CreateClient().GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/Product", await response.Content.ReadAsStringAsync());
    }
}
