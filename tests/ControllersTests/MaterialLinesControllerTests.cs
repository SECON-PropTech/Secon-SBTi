using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Models;
using Xunit;

namespace tests.ControllersTests;

/// <summary>
/// Unit tests for MaterialLinesController with InMemory-database.
/// Delete is covered in IntegrationsTests.PostgresTests (ProductPeriodEntryUpdateTests, with PostgreSQL).
/// </summary>
public class MaterialLinesControllerTests
{
    private static readonly DateOnly DefaultDate = new(2025, 5, 10);

    /****************Helpers*******************/
    private static MaterialLinesController CreateController(ApplicationDbContext db) =>
        new(db) { ProblemDetailsFactory = CreateProblemDetailsFactory() };

    // ValidationProblem() needs ProblemDetailsFactory. A simple replacement is used.
    private static ProblemDetailsFactory CreateProblemDetailsFactory()
    {
        var factory = Substitute.For<ProblemDetailsFactory>();
        factory
            .CreateValidationProblemDetails(
                Arg.Any<HttpContext>(),
                Arg.Any<ModelStateDictionary>(),
                Arg.Any<int?>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<string?>())
            .Returns(call => new ValidationProblemDetails(call.ArgAt<ModelStateDictionary>(1))
            {
                Status = call.ArgAt<int?>(2) ?? StatusCodes.Status400BadRequest,
                Title = call.ArgAt<string?>(3)
            });

        return factory;
    }

    private static MaterialLineRequest CreateRequest(
        Guid productId,
        decimal quantity = 5m,
        DateOnly? date = null,
        string measurementQuality = "estimated",
        string? comment = "Kommentar") => new()
    {
        ProductId = productId,
        Quantity = quantity,
        Date = date ?? DefaultDate,
        MeasurementQuality = measurementQuality,
        Comment = comment
    };

    private static SoldProduct AddProduct(ApplicationDbContext db, string name = "Fläkt A")
    {
        var product = new SoldProduct { Id = Guid.NewGuid(), Name = name, MeasurementQuality = "estimated" };
        db.SoldProducts.Add(product);
        return product;
    }

    private static MobigoMaterialLine AddLine(
        ApplicationDbContext db,
        SoldProduct product,
        decimal quantity,
        DateOnly date,
        bool imported = false,
        Guid? id = null)
    {
        var line = new MobigoMaterialLine
        {
            Id = id ?? Guid.NewGuid(),
            ProductId = product.Id,
            Quantity = quantity,
            Date = date,
            MeasurementQuality = "measured",
            Comment = "Ursprunglig kommentar"
        };

        if (imported)
        {
            line.ImportBatchId = Guid.NewGuid();
            line.MobigoWorkOrderId = "UPPDRAG-1";
        }

        db.MobigoMaterialLines.Add(line);
        return line;
    }

    private static async Task SaveAsync(ApplicationDbContext db)
    {
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    private static Task<MobigoMaterialLine> ReadLineAsync(ApplicationDbContext db, Guid id) =>
        db.MobigoMaterialLines.AsNoTracking().SingleAsync(line => line.Id == id);

    private static Guid ReadCreatedId(ObjectResult result) =>
        (Guid)result.Value!.GetType().GetProperty("Id")!.GetValue(result.Value)!;

    private static Guid FixedId(int number) => Guid.Parse($"00000000-0000-0000-0000-{number:D12}");

    /****************GetByProductAndYear*******************/

    [Fact]
    public async Task GetByProductAndYear_SortsByDateThenId()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db);
        var lateLine = AddLine(db, product, 1, new DateOnly(2025, 9, 1));
        var sameDaySecond = AddLine(db, product, 2, new DateOnly(2025, 3, 1), id: FixedId(2));
        var sameDayFirst = AddLine(db, product, 3, new DateOnly(2025, 3, 1), id: FixedId(1));
        await SaveAsync(db);

        var result = await CreateController(db).GetByProductAndYear(product.Id, 2025);
        result.Select(line => line.Id).Should().Equal(sameDayFirst.Id, sameDaySecond.Id, lateLine.Id);
    }

    [Fact]
    public async Task GetByProductAndYear_MarksImportedLinesAsNotManual()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db);
        AddLine(db, product, 1, new DateOnly(2025, 1, 10), imported: false);
        AddLine(db, product, 2, new DateOnly(2025, 2, 10), imported: true);
        await SaveAsync(db);

        var result = await CreateController(db).GetByProductAndYear(product.Id, 2025);
        result.Should().HaveCount(2);
        result[0].IsManual.Should().BeTrue();
        result[1].IsManual.Should().BeFalse();
    }

    [Fact]
    public async Task GetByProductAndYear_DecemberIncludesDec31AndExcludesNextYear()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db);
        AddLine(db, product, 1, new DateOnly(2025, 11, 30));
        var inDecember = AddLine(db, product, 2, new DateOnly(2025, 12, 31));
        AddLine(db, product, 3, new DateOnly(2026, 1, 1));
        await SaveAsync(db);

        var result = await CreateController(db).GetByProductAndYear(product.Id, 2025, 12);

        result.Should().ContainSingle().Which.Id.Should().Be(inDecember.Id);
    }

    [Fact]
    public async Task GetByProductAndYear_ReturnsAllFieldsOfALine()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db);
        var line = AddLine(db, product, 12.5m, new DateOnly(2025, 4, 2));
        await SaveAsync(db);

        var result = await CreateController(db).GetByProductAndYear(product.Id, 2025);
        var response = result.Should().ContainSingle().Subject;
        response.Id.Should().Be(line.Id);
        response.ProductId.Should().Be(product.Id);
        response.Quantity.Should().Be(12.5m);
        response.Date.Should().Be(new DateOnly(2025, 4, 2));
        response.MeasurementQuality.Should().Be("measured");
        response.Comment.Should().Be("Ursprunglig kommentar");
    }

    /***************************Create******************************/
    [Fact]
    public async Task Create_SavesManualLineAndReturns201WithId()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db);
        await SaveAsync(db);

        var result = await CreateController(db).Create(
            CreateRequest(product.Id, quantity: 7.5m, date: new DateOnly(2025, 6, 15), measurementQuality: "measured", comment: "Uppmätt"));

        var created = result.Should().BeOfType<ObjectResult>().Subject;
        created.StatusCode.Should().Be(StatusCodes.Status201Created);

        var saved = await ReadLineAsync(db, ReadCreatedId(created));
        saved.ProductId.Should().Be(product.Id);
        saved.Quantity.Should().Be(7.5m);
        saved.Date.Should().Be(new DateOnly(2025, 6, 15));
        saved.MeasurementQuality.Should().Be("measured");
        saved.Comment.Should().Be("Uppmätt");
    }

    [Fact]
    public async Task Create_MarksLineAsManualWithoutImportBatchOrWorkOrder()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db);
        await SaveAsync(db);

        var result = await CreateController(db).Create(CreateRequest(product.Id));
        var saved = await ReadLineAsync(db, ReadCreatedId(result.Should().BeOfType<ObjectResult>().Subject));
        saved.ImportBatchId.Should().BeNull();
        saved.MobigoWorkOrderId.Should().BeNull();
    }

    [Fact]
    public async Task Create_AllowsZeroQuantityAndMissingComment()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db);
        await SaveAsync(db);

        var result = await CreateController(db).Create(CreateRequest(product.Id, quantity: 0m, comment: null));
        var saved = await ReadLineAsync(db, ReadCreatedId(result.Should().BeOfType<ObjectResult>().Subject));
        saved.Quantity.Should().Be(0m);
        saved.Comment.Should().BeNull();
    }

    [Fact]
    public async Task Create_UnknownProduct_Returns400OnProductIdAndSavesNothing()
    {
        using var db = TestDatabase.Create();
        var result = await CreateController(db).Create(CreateRequest(Guid.NewGuid()));
        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        var problem = badRequest.Value.Should().BeOfType<ValidationProblemDetails>().Subject;
        problem.Errors.Should().ContainKey("productId");
        problem.Errors["productId"].Should().Contain("Produkten finns inte.");
        (await db.MobigoMaterialLines.CountAsync()).Should().Be(0);
    }

    /****************************Update********************************/

    [Fact]
    public async Task Update_ReplacesEditableFieldsAndReturnsNoContent()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db);
        var line = AddLine(db, product, 12, new DateOnly(2025, 3, 1));
        await SaveAsync(db);

        var result = await CreateController(db).Update(line.Id,
            CreateRequest(product.Id, quantity: 28m, date: new DateOnly(2025, 4, 1), measurementQuality: "estimated", comment: "Korrigerat antal"));

        result.Should().BeOfType<NoContentResult>();
        var saved = await ReadLineAsync(db, line.Id);
        saved.Quantity.Should().Be(28m);
        saved.Date.Should().Be(new DateOnly(2025, 4, 1));
        saved.MeasurementQuality.Should().Be("estimated");
        saved.Comment.Should().Be("Korrigerat antal");
    }

    [Fact]
    public async Task Update_NullComment_ClearsTheComment()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db);
        var line = AddLine(db, product, 12, new DateOnly(2025, 3, 1));
        await SaveAsync(db);
        await CreateController(db).Update(line.Id, CreateRequest(product.Id, comment: null));
        (await ReadLineAsync(db, line.Id)).Comment.Should().BeNull();
    }

    [Fact]
    public async Task Update_ImportedLine_KeepsImportBatchAndWorkOrder()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db);
        var line = AddLine(db, product, 12, new DateOnly(2025, 3, 1), imported: true);
        await SaveAsync(db);

        var result = await CreateController(db).Update(line.Id, CreateRequest(product.Id, quantity: 99m));
        result.Should().BeOfType<NoContentResult>();
        var saved = await ReadLineAsync(db, line.Id);
        saved.Quantity.Should().Be(99m);
        saved.ImportBatchId.Should().Be(line.ImportBatchId);
        saved.MobigoWorkOrderId.Should().Be("UPPDRAG-1");
    }

    [Fact]
    public async Task Update_CanMoveLineToAnotherProduct()
    {
        using var db = TestDatabase.Create();
        var original = AddProduct(db, "Fläkt A");
        var other = AddProduct(db, "Pump B");
        var line = AddLine(db, original, 12, new DateOnly(2025, 3, 1));
        await SaveAsync(db);

        var result = await CreateController(db).Update(line.Id, CreateRequest(other.Id));
        result.Should().BeOfType<NoContentResult>();
        (await ReadLineAsync(db, line.Id)).ProductId.Should().Be(other.Id);
    }

    [Fact]
    public async Task Update_UnknownLine_ReturnsNotFound()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db);
        await SaveAsync(db);
        var result = await CreateController(db).Update(Guid.NewGuid(), CreateRequest(product.Id));
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Update_UnknownProduct_Returns400AndChangesNothing()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db);
        var line = AddLine(db, product, 12, new DateOnly(2025, 3, 1));
        await SaveAsync(db);

        var result = await CreateController(db).Update(line.Id, CreateRequest(Guid.NewGuid(), quantity: 99m));
        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().BeOfType<ValidationProblemDetails>()
            .Which.Errors.Should().ContainKey("productId");

        var saved = await ReadLineAsync(db, line.Id);
        saved.ProductId.Should().Be(product.Id);
        saved.Quantity.Should().Be(12m);
        saved.Comment.Should().Be("Ursprunglig kommentar");
    }

    [Fact]
    public async Task Update_OnlyChangesTheRequestedLine()
    {
        using var db = TestDatabase.Create();
        var product = AddProduct(db);
        var target = AddLine(db, product, 12, new DateOnly(2025, 3, 1));
        var untouched = AddLine(db, product, 5, new DateOnly(2025, 3, 2));
        await SaveAsync(db);
        await CreateController(db).Update(target.Id, CreateRequest(product.Id, quantity: 99m));
        (await ReadLineAsync(db, untouched.Id)).Quantity.Should().Be(5m);
    }

    /*********************************Routing***********************************/

    [Fact]
    public void Controller_IsApiControllerWithExpectedRoute()
    {
        var type = typeof(MaterialLinesController);
        type.Should().BeDecoratedWith<ApiControllerAttribute>();
        type.Should().BeDecoratedWith<RouteAttribute>(attribute => attribute.Template == "api/material-lines");
    }

    [Fact]
    public void Endpoints_UseExpectedHttpMethodsAndRoutes()
    {
        var type = typeof(MaterialLinesController);

        type.GetMethod(nameof(MaterialLinesController.GetByProductAndYear))!
            .Should().BeDecoratedWith<HttpGetAttribute>();
        type.GetMethod(nameof(MaterialLinesController.Create))!
            .Should().BeDecoratedWith<HttpPostAttribute>();
        type.GetMethod(nameof(MaterialLinesController.Update))!
            .Should().BeDecoratedWith<HttpPutAttribute>(attribute => attribute.Template == "{id:guid}");
        type.GetMethod(nameof(MaterialLinesController.Delete))!
            .Should().BeDecoratedWith<HttpDeleteAttribute>(attribute => attribute.Template == "{id:guid}");
    }
}