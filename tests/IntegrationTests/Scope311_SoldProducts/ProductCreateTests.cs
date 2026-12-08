using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.DTOs;
using tests.IntegrationTests.PostgresTests.Infrastructure;

namespace tests.IntegrationTests.Scope311_SoldProducts;

/// <summary>
/// Testar att POST /api/products ger 400 i stället för 500 när databasens unika index stoppar en dubblett.
/// Körs mot Postgres eftersom InMemory-databasen inte kontrollerar unika index.
/// </summary>
[Collection("db")]
public class ProductCreateTests(PostgresFixture fixture)
    : DbTestBase(fixture)
{
    [Fact]
    public async Task Create_returns_400_for_same_name_without_article_number()
    {
        await using var dbContext = CreateContext();

        // Alla testrader rullas tillbaka när transaktionen avslutas.
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var name = Unique("Fläkt");
        var controller = new ProductsController(dbContext);
        await controller.Create(new CreateSoldProductRequest { Name = name });

        // Indexet bryr sig inte om stora och små bokstäver eller extra mellanslag.
        var result = await controller.Create(new CreateSoldProductRequest { Name = $"  {name.ToUpperInvariant()} " });

        Assert.Equal(["Det finns redan en produkt utan artikelnummer med det namnet."], ErrorsOf(result)["name"]);
    }

    [Fact]
    public async Task Create_returns_400_for_used_article_number()
    {
        await using var dbContext = CreateContext();
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var articleNo = Unique("FZ");
        var controller = new ProductsController(dbContext);
        await controller.Create(new CreateSoldProductRequest { Name = Unique("Fläkt"), ArticleNo = articleNo });

        var result = await controller.Create(new CreateSoldProductRequest { Name = Unique("Fläkt"), ArticleNo = articleNo });

        Assert.Equal(["Artikelnumret används redan av en annan produkt."], ErrorsOf(result)["articleNo"]);
    }

    [Fact]
    public async Task Create_allows_same_name_when_article_numbers_differ()
    {
        await using var dbContext = CreateContext();
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var name = Unique("Fläkt");
        var controller = new ProductsController(dbContext);
        await controller.Create(new CreateSoldProductRequest { Name = name, ArticleNo = Unique("FZ") });

        var result = await controller.Create(new CreateSoldProductRequest { Name = name, ArticleNo = Unique("FZ") });

        Assert.Equal(201, Assert.IsType<ObjectResult>(result).StatusCode);
        Assert.Equal(2, await dbContext.SoldProducts.CountAsync(product => product.Name == name));
    }

    private static IDictionary<string, string[]> ErrorsOf(IActionResult result)
    {
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        return Assert.IsType<ValidationProblemDetails>(badRequest.Value).Errors;
    }
}
