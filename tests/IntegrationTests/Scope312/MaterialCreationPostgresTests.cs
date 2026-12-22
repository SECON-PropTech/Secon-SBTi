using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.DTOs.Scope312;
using SeconSbtiBackend.Models;
using tests.IntegrationTests.PostgresTests.Infrastructure;
using Xunit;

namespace tests.IntegrationTests.Scope312;

/// <summary>
/// Verifies persistence and the treatment reference against PostgreSQL.
/// </summary>
[Collection("db")]
public class MaterialCreationPostgresTests(PostgresFixture fixture)
    : DbTestBase(fixture)
{
    [Fact]
    public async Task Create_saves_material_without_linking_a_product()
    {
        await using var db = CreateContext();
        await using var transaction =
            await db.Database.BeginTransactionAsync();

        var treatment = new WasteTreatment
        {
            Id = Guid.NewGuid(),
            Name = $"Materialbehandling-{Guid.NewGuid():N}"
        };

        db.WasteTreatments.Add(treatment);
        await db.SaveChangesAsync();

        var name = $"Testmaterial-{Guid.NewGuid():N}";
        var controller = new MaterialsController(db);

        var result = await controller.Create(
            new CreateMaterialRequest
            {
                Name = $" {name} ",
                TreatmentId = treatment.Id
            },
            CancellationToken.None);

        var response = Assert.IsType<ObjectResult>(result);

        Assert.Equal(201, response.StatusCode);

        var created = Assert.IsType<MaterialResponse>(response.Value);

        var saved = await db.Materials
            .AsNoTracking()
            .SingleAsync(material => material.Id == created.Id);

        Assert.Equal(name, saved.Name);
        Assert.Equal(treatment.Id, saved.EolTreatmentId);
        Assert.Equal(treatment.Name, created.TreatmentName);

        Assert.False(await db.SoldProductMaterials
            .AnyAsync(row => row.MaterialId == created.Id));
    }
}