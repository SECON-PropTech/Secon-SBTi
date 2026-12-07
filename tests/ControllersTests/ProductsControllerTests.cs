using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Models;

namespace tests.ControllersTests;

public class ProductsControllerTests
{
    /// <summary>
    /// Tests the Update method of the ProductsController class to make sure all values are saved.
    /// </summary>
    [Fact]
    public async Task Update_saves_the_new_values()
    {
        using var dbContext = TestDatabase.Create();
        var product = AddEmptyProduct(dbContext);

        var fansGroup = new ProductGroup
        {
            Id = Guid.NewGuid(),
            Name = "Fläktar"
        };

        dbContext.ProductGroups.Add(fansGroup);
        await dbContext.SaveChangesAsync();

        var result = await new ProductsController(dbContext).Update(
            product.Id,
            new UpdateSoldProductRequest
            {
                groupId = fansGroup.Id,
                UpdateGroup = true,
                KwhPerYear = 50,
                LifetimeYears = 10,
                MeasurementQuality = "measured",
                Comment = "Uppmätt 2025"
            });

        result.Should().BeOfType<NoContentResult>();
        product.GroupId.Should().Be(fansGroup.Id);
        product.KwhPerYear.Should().Be(50);
        product.LifetimeYears.Should().Be(10);
        product.MeasurementQuality.Should().Be("measured");
        product.Comment.Should().Be("Uppmätt 2025");
    }

    /// <summary>
    /// Tests the Update method of the ProductsController class to make sure null clears a value instead of turning it into 0 (IF-SG.03).
    /// </summary>
    [Fact]
    public async Task Update_clears_values_that_are_sent_as_null()
    {
        using var dbContext = TestDatabase.Create();
        var product = AddEmptyProduct(dbContext);
        product.KwhPerYear = 50;
        product.LifetimeYears = 10;
        await dbContext.SaveChangesAsync();

        await new ProductsController(dbContext).Update(
            product.Id,
            new UpdateSoldProductRequest
            {
                MeasurementQuality = "estimated"
            });

        product.KwhPerYear.Should().BeNull();
        product.LifetimeYears.Should().BeNull();
    }

    /// <summary>
    /// Tests the Update method of the ProductsController class to make sure an unknown product gives 404 Not Found.
    /// </summary>
    [Fact]
    public async Task Update_returns_not_found_for_unknown_product()
    {
        using var dbContext = TestDatabase.Create();

        var result = await new ProductsController(dbContext).Update(
            Guid.NewGuid(),
            new UpdateSoldProductRequest
            {
                MeasurementQuality = "estimated"
            });

        result.Should().BeOfType<NotFoundResult>();
    }

    /// <summary>
    /// Tests the Update method of the ProductsController class to make sure an unknown group gives 400 Bad Request and nothing is changed.
    /// </summary>
    [Fact]
    public async Task Update_returns_bad_request_for_unknown_group()
    {
        using var dbContext = TestDatabase.Create();
        var product = AddEmptyProduct(dbContext);
        await dbContext.SaveChangesAsync();

        var result = await new ProductsController(dbContext).Update(
            product.Id,
            new UpdateSoldProductRequest
            {
                groupId = Guid.NewGuid(),
                UpdateGroup = true,
                MeasurementQuality = "estimated"
            });

        ErrorsOf(result).Should()
            .ContainKey(nameof(UpdateSoldProductRequest.groupId))
            .WhoseValue.Should().Equal("Produktgruppen finns inte.");

        product.GroupId.Should().BeNull();
    }

    [Fact]
    public async Task UpdateGroup_preserves_other_product_fields()
    {
        using var dbContext = TestDatabase.Create();

        var product = AddEmptyProduct(dbContext);
        product.KwhPerYear = 50m;
        product.LifetimeYears = 10m;
        product.MeasurementQuality = "measured";
        product.Comment = "Befintlig kommentar";

        var group = new ProductGroup
        {
            Id = Guid.NewGuid(),
            Name = "Fläktar"
        };

        dbContext.ProductGroups.Add(group);
        await dbContext.SaveChangesAsync();

        var result = await new ProductsController(dbContext).UpdateGroup(
            product.Id,
            new UpdateProductGroupRequest
            {
                GroupId = group.Id
            });

        Assert.IsType<NoContentResult>(result);

        dbContext.ChangeTracker.Clear();

        var savedProduct = await dbContext.SoldProducts.FindAsync(product.Id);

        Assert.NotNull(savedProduct);
        Assert.Equal(group.Id, savedProduct.GroupId);
        Assert.Equal(50m, savedProduct.KwhPerYear);
        Assert.Equal(10m, savedProduct.LifetimeYears);
        Assert.Equal("measured", savedProduct.MeasurementQuality);
        Assert.Equal("Befintlig kommentar", savedProduct.Comment);
    }

    [Fact]
    public async Task GetAll_returns_products_sorted_by_name()
    {
        using var dbContext = TestDatabase.Create();

        dbContext.SoldProducts.AddRange(
            new SoldProduct
            {
                Id = Guid.NewGuid(),
                Name = "Zink",
                MeasurementQuality = "estimated"
            },
            new SoldProduct
            {
                Id = Guid.NewGuid(),
                Name = "Aluminium",
                MeasurementQuality = "measured"
            },
            new SoldProduct
            {
                Id = Guid.NewGuid(),
                Name = "Betong",
                MeasurementQuality = "estimated"
            });

        await dbContext.SaveChangesAsync();

        var controller = new ProductsController(dbContext);
        var result = await controller.GetAll();

        result.Select(product => product.Name)
            .Should().Equal("Aluminium", "Betong", "Zink");
    }

    [Fact]
    public async Task GetAll_returns_product_with_group_name()
    {
        using var dbContext = TestDatabase.Create();

        var group = new ProductGroup
        {
            Id = Guid.NewGuid(),
            Name = "Fläktar"
        };

        var product = new SoldProduct
        {
            Id = Guid.NewGuid(),
            Name = "Ventilation",
            MeasurementQuality = "measured",
            GroupId = group.Id,
            Group = group
        };

        dbContext.ProductGroups.Add(group);
        dbContext.SoldProducts.Add(product);
        await dbContext.SaveChangesAsync();

        var controller = new ProductsController(dbContext);
        var result = await controller.GetAll();

        var response = result.Should().ContainSingle().Subject;
        response.GroupId.Should().Be(group.Id);
        response.GroupName.Should().Be("Fläktar");
    }

    [Fact]
    public async Task GetAll_returns_null_group_name_when_product_has_no_group()
    {
        using var dbContext = TestDatabase.Create();

        dbContext.SoldProducts.Add(new SoldProduct
        {
            Id = Guid.NewGuid(),
            Name = "Ventilation",
            MeasurementQuality = "estimated",
            GroupId = null
        });

        await dbContext.SaveChangesAsync();

        var controller = new ProductsController(dbContext);
        var result = await controller.GetAll();

        var response = result.Should().ContainSingle().Subject;
        response.GroupId.Should().BeNull();
        response.GroupName.Should().BeNull();
    }

    [Fact]
    public async Task GetAll_returns_empty_list_when_no_products_exist()
    {
        using var dbContext = TestDatabase.Create();

        var controller = new ProductsController(dbContext);
        var result = await controller.GetAll();

        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Update_energy_edit_preserves_group_changed_after_form_opened(
    bool initiallyUngrouped,
    bool changeGroupThroughGeneralUpdate)
    {
        using var dbContext = TestDatabase.Create();

        var originalGroup = new ProductGroup
        {
            Id = Guid.NewGuid(),
            Name = "Ursprunglig grupp"
        };

        var currentGroup = new ProductGroup
        {
            Id = Guid.NewGuid(),
            Name = "Ny grupp"
        };

        dbContext.ProductGroups.AddRange(originalGroup, currentGroup);

        var product = AddEmptyProduct(dbContext);
        product.GroupId = initiallyUngrouped ? null : originalGroup.Id;
        product.KwhPerYear = 50m;
        product.LifetimeYears = 10m;
        await dbContext.SaveChangesAsync();

        // Formuläret har kvar gruppen som gällde när redigeringen började.
        var energyRequest = new UpdateSoldProductRequest
        {
            groupId = product.GroupId,
            KwhPerYear = 75m,
            LifetimeYears = 10m,
            MeasurementQuality = "measured",
            Comment = "Uppdaterad energi"
        };

        var controller = new ProductsController(dbContext);

        IActionResult groupResult;

        if (changeGroupThroughGeneralUpdate)
        {
            groupResult = await controller.Update(
                product.Id,
                new UpdateSoldProductRequest
                {
                    groupId = currentGroup.Id,
                    UpdateGroup = true,
                    KwhPerYear = 50m,
                    LifetimeYears = 10m,
                    MeasurementQuality = "estimated"
                });
        }
        else
        {
            groupResult = await controller.UpdateGroup(
                product.Id,
                new UpdateProductGroupRequest
                {
                    GroupId = currentGroup.Id
                });
        }

        groupResult.Should().BeOfType<NoContentResult>();
        dbContext.ChangeTracker.Clear();

        var result = await controller.Update(product.Id, energyRequest);

        result.Should().BeOfType<NoContentResult>();
        dbContext.ChangeTracker.Clear();

        var saved = await dbContext.SoldProducts.FindAsync(product.Id);

        saved.Should().NotBeNull();
        saved!.GroupId.Should().Be(currentGroup.Id);
        saved.KwhPerYear.Should().Be(75m);
        saved.LifetimeYears.Should().Be(10m);
        saved.MeasurementQuality.Should().Be("measured");
        saved.Comment.Should().Be("Uppdaterad energi");
    }


    [Fact]
    public async Task Update_can_intentionally_clear_the_group()
    {
        using var dbContext = TestDatabase.Create();

        var group = new ProductGroup
        {
            Id = Guid.NewGuid(),
            Name = "Fläktar"
        };

        dbContext.ProductGroups.Add(group);

        var product = AddEmptyProduct(dbContext);
        product.GroupId = group.Id;
        product.KwhPerYear = 50m;
        product.LifetimeYears = 10m;
        await dbContext.SaveChangesAsync();

        var result = await new ProductsController(dbContext).Update(
            product.Id,
            new UpdateSoldProductRequest
            {
                groupId = null,
                UpdateGroup = true,
                KwhPerYear = 50m,
                LifetimeYears = 10m,
                MeasurementQuality = "measured"
            });

        result.Should().BeOfType<NoContentResult>();
        dbContext.ChangeTracker.Clear();

        var saved = await dbContext.SoldProducts.FindAsync(product.Id);

        saved.Should().NotBeNull();
        saved!.GroupId.Should().BeNull();
        saved.KwhPerYear.Should().Be(50m);
        saved.LifetimeYears.Should().Be(10m);
    }

    /// <summary>
    /// Test helper: adds a product without any data, like one that just came in from Mobigo.
    /// </summary>
    /// <summary>
    /// Tests the UpdateGroup method to make sure an unknown product gives 404 Not Found.
    /// </summary>
    [Fact]
    public async Task UpdateGroup_returns_not_found_for_unknown_product()
    {
        using var dbContext = TestDatabase.Create();

        var result = await new ProductsController(dbContext).UpdateGroup(
            Guid.NewGuid(),
            new UpdateProductGroupRequest { GroupId = Guid.NewGuid() });

        result.Should().BeOfType<NotFoundResult>();
    }

    /// <summary>
    /// Tests the UpdateGroup method to make sure an unknown group gives 400 Bad Request and the product keeps its group.
    /// </summary>
    [Fact]
    public async Task UpdateGroup_returns_bad_request_for_unknown_group()
    {
        using var dbContext = TestDatabase.Create();
        var product = AddEmptyProduct(dbContext);
        await dbContext.SaveChangesAsync();

        var result = await new ProductsController(dbContext).UpdateGroup(
            product.Id,
            new UpdateProductGroupRequest { GroupId = Guid.NewGuid() });

        ErrorsOf(result).Should().ContainKey("groupId");
        product.GroupId.Should().BeNull();
    }

    /// <summary>
    /// Tests the Create method to make sure a product added from Scope 3.11 gets its energy values,
    /// and that the Scope 3.12 values are left empty for the Scope 3.12 page to fill in.
    /// </summary>
    [Fact]
    public async Task Create_from_Scope_311_saves_energy_values_and_leaves_materials_empty()
    {
        using var dbContext = TestDatabase.Create();
        var group = new ProductGroup { Id = Guid.NewGuid(), Name = "Fläktar" };
        dbContext.ProductGroups.Add(group);
        await dbContext.SaveChangesAsync();

        var result = await new ProductsController(dbContext).Create(new CreateSoldProductRequest
        {
            Name = " Fläkt Z ",
            ArticleNo = " FZ-200 ",
            GroupId = group.Id,
            KwhPerYear = 45,
            LifetimeYears = 15
        });

        var created = result.Should().BeOfType<ObjectResult>().Subject;
        created.StatusCode.Should().Be(StatusCodes.Status201Created);

        var product = dbContext.SoldProducts.Single();
        product.Name.Should().Be("Fläkt Z");
        product.ArticleNo.Should().Be("FZ-200");
        product.GroupId.Should().Be(group.Id);
        product.KwhPerYear.Should().Be(45);
        product.LifetimeYears.Should().Be(15);
        product.MeasurementQuality.Should().Be("estimated");
        dbContext.SoldProductMaterials.Should().BeEmpty();
    }

    /// <summary>
    /// Tests the Create method to make sure a product added from Scope 3.12 keeps kWh and lifetime as null,
    /// so the Scope 3.11 report shows them as missing instead of 0 (IF-SG.03).
    /// </summary>
    [Fact]
    public async Task Create_from_Scope_312_leaves_energy_values_null()
    {
        using var dbContext = TestDatabase.Create();

        await new ProductsController(dbContext).Create(new CreateSoldProductRequest { Name = "Kylrör K", ArticleNo = " " });

        var product = dbContext.SoldProducts.Single();
        product.ArticleNo.Should().BeNull();
        product.GroupId.Should().BeNull();
        product.KwhPerYear.Should().BeNull();
        product.LifetimeYears.Should().BeNull();
    }

    /// <summary>
    /// Tests the Create method to make sure an unknown group gives 400 Bad Request and nothing is saved.
    /// </summary>
    [Fact]
    public async Task Create_returns_bad_request_for_unknown_group()
    {
        using var dbContext = TestDatabase.Create();

        var result = await new ProductsController(dbContext).Create(new CreateSoldProductRequest
        {
            Name = "Fläkt Z",
            GroupId = Guid.NewGuid()
        });

        ErrorsOf(result).Should().ContainKey("groupId");
        dbContext.SoldProducts.Should().BeEmpty();
    }

    /// <summary>
    /// Tests the Create method to make sure an article number that is already used gives 400 Bad Request instead of a 500 from the database.
    /// </summary>
    [Fact]
    public async Task Create_returns_bad_request_when_article_number_is_used()
    {
        using var dbContext = TestDatabase.Create();
        var existing = AddEmptyProduct(dbContext);
        existing.ArticleNo = "FZ-200";
        await dbContext.SaveChangesAsync();

        var result = await new ProductsController(dbContext).Create(new CreateSoldProductRequest
        {
            Name = "Fläkt Z",
            ArticleNo = "FZ-200"
        });

        ErrorsOf(result)["articleNo"].Should().Equal("Artikelnumret används redan av en annan produkt.");
        dbContext.SoldProducts.Should().ContainSingle();
    }

    private static IDictionary<string, string[]> ErrorsOf(IActionResult result)
    {
        return result.Should().BeOfType<BadRequestObjectResult>().Subject
            .Value.Should().BeOfType<ValidationProblemDetails>().Subject.Errors;
    }

    private static SoldProduct AddEmptyProduct(ApplicationDbContext dbContext)
    {
        var product = new SoldProduct
        {
            Id = Guid.NewGuid(),
            Name = "Fläkt A",
            MeasurementQuality = "estimated"
        };

        dbContext.SoldProducts.Add(product);
        return product;
    }


}