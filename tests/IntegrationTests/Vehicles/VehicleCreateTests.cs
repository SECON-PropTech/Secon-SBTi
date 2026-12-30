using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.DTOs;
using tests.IntegrationTests.PostgresTests.Infrastructure;

namespace tests.IntegrationTests.Vehicles;

/// <summary>
/// Testar att POST /api/vehicles ger 400 i stället för 500 när registreringsnumret redan finns.
/// Körs mot Postgres eftersom InMemory-databasen inte ger samma fel vid dubbletter.
/// </summary>
[Collection("db")]
public class VehicleCreateTests(PostgresFixture fixture)
    : DbTestBase(fixture)
{
    [Theory]
    [InlineData("ABC123")]
    [InlineData("abc 123")]
    [InlineData("abc-123")]
    public async Task Create_returns_400_for_registered_number(string duplicate)
    {
        await using var dbContext = CreateContext();

        // Alla testrader rullas tillbaka när transaktionen avslutas.
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var controller = new VehiclesController(dbContext);
        await controller.Create(new CreateVehicleRequest { RegistrationNumber = "ABC123", VehicleType = "Bil" });

        // Annars stoppar EF den andra sparningen innan den når databasen.
        dbContext.ChangeTracker.Clear();

        var result = await controller.Create(
            new CreateVehicleRequest { RegistrationNumber = duplicate, VehicleType = "Buss" });

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var problem = Assert.IsType<ValidationProblemDetails>(badRequest.Value);
        Assert.Equal(["Registreringsnumret är redan registrerat."], problem.Errors["registrationNumber"]);

        // Det första fordonet är kvar och oförändrat.
        var saved = await dbContext.Vehicles.AsNoTracking().SingleAsync(vehicle => vehicle.RegistrationNumber == "ABC123");
        Assert.Equal("Bil", saved.VehicleType);
    }
}
