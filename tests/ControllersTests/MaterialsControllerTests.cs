using FluentAssertions;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.DTOs.Scope312;
using SeconSbtiBackend.Models;
using Xunit;

namespace tests.ControllersTests;

/// <summary>
/// Tests the material catalogue using the existing InMemory test database.
/// Checks sorting, treatment information and materials without product links.
/// </summary>
public class MaterialsControllerTests
{
    [Fact]
    public async Task GetAll_returns_all_materials_sorted_by_name_with_treatment()
    {
        using var dbContext = TestDatabase.Create();

        var recycling = new WasteTreatment
        {
            Id = Guid.NewGuid(),
            Name = "Materialåtervinning"
        };

        var energyRecovery = new WasteTreatment
        {
            Id = Guid.NewGuid(),
            Name = "Energiåtervinning"
        };

        var steel = new Material
        {
            Id = Guid.NewGuid(),
            Name = "Stål",
            EolTreatmentId = recycling.Id,
            EolTreatment = recycling
        };

        var plastic = new Material
        {
            Id = Guid.NewGuid(),
            Name = "ABS-plast",
            EolTreatmentId = energyRecovery.Id,
            EolTreatment = energyRecovery
        };

        // No product links are created: unused materials must also be returned.
        dbContext.Materials.AddRange(steel, plastic);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var controller = new MaterialsController(dbContext);

        var result = await controller.GetAll(CancellationToken.None);

        result.Should().Equal(
            new MaterialResponse(
                plastic.Id,
                "ABS-plast",
                energyRecovery.Id,
                "Energiåtervinning"),
            new MaterialResponse(
                steel.Id,
                "Stål",
                recycling.Id,
                "Materialåtervinning"));
    }

    [Fact]
    public async Task GetAll_returns_empty_list_when_no_materials_exist()
    {
        using var dbContext = TestDatabase.Create();

        var controller = new MaterialsController(dbContext);

        var result = await controller.GetAll(CancellationToken.None);

        result.Should().BeEmpty();
    }
}