using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Models;
using tests.ControllersTests;
using tests.IntegrationTests.PostgresTests.Infrastructure;

namespace tests.IntegrationTests.Vehicles;

[Collection("db")]
public class VehicleUsageHttpTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Vehicle_and_fuel_registration_round_trip()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await PostgresFixture.ApplyMigrationsAsync(connectionString);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        var userId = Guid.NewGuid();
        await using (var db = new ApplicationDbContext(options))
        {
            db.AppUsers.Add(new AppUser
            {
                Id = userId,
                FirstName = "Test",
                LastName = "User",
                Email = "vehicle-fuel@example.test",
                Roles =
                [
                    new Role
                    {
                        Name = "Vehicle test",
                        RolePermissions =
                        [
                            new RolePermission { Permission = "ReadVehicles" },
                            new RolePermission { Permission = "WriteVehicles" }
                        ]
                    }
                ]
            });
            await db.SaveChangesAsync();
        }

        using var factory = new VehicleApiFactory(connectionString);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add(HeaderAuthenticationHandler.UserHeader, userId.ToString());

        using var vehicle = await client.PostAsJsonAsync("/api/vehicles", new { registrationNumber = "ABC123" });
        Assert.Equal(HttpStatusCode.Created, vehicle.StatusCode);
        var empty = await client.GetFromJsonAsync<JsonElement>("/api/vehicle-usage?year=2025");
        Assert.Equal(0, empty.GetArrayLength());

        using var created = await client.PostAsJsonAsync("/api/vehicle-usage", new
        {
            registrationNumber = "ABC123",
            fuelType = "Diesel",
            date = "2025-06-15",
            value = 0,
            unit = "liter",
            measurementQuality = "measured"
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var result = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = result.GetProperty("id").GetGuid();
        var rows = await client.GetFromJsonAsync<JsonElement>("/api/vehicle-usage?year=2025");
        Assert.Equal(1, rows.GetArrayLength());
        Assert.Equal(id, rows[0].GetProperty("id").GetGuid());
        Assert.Equal(0m, rows[0].GetProperty("value").GetDecimal());

        using var updated = await client.PutAsJsonAsync($"/api/vehicle-usage/{id}", new
        {
            registrationNumber = "ABC123",
            fuelType = "El",
            date = "2026-01-10",
            value = 12.5m,
            unit = "kWh",
            measurementQuality = "estimated",
            sourceSystem = "autoplan"
        });
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        Assert.Equal(0, (await client.GetFromJsonAsync<JsonElement>("/api/vehicle-usage?year=2025")).GetArrayLength());
        var updatedRows = await client.GetFromJsonAsync<JsonElement>("/api/vehicle-usage?year=2026");
        Assert.Equal(1, updatedRows.GetArrayLength());
        Assert.Equal(12.5m, updatedRows[0].GetProperty("value").GetDecimal());
        Assert.Equal("Ospecificerat", updatedRows[0].GetProperty("energyOrigin").GetString());

        using var type = await client.PutAsJsonAsync("/api/vehicles/ABC123/type", new { vehicleType = "Bil" });
        Assert.Equal(HttpStatusCode.NoContent, type.StatusCode);
        await using (var db = new ApplicationDbContext(options))
        {
            var saved = await db.VehicleUsages.SingleAsync();
            Assert.Equal(userId, saved.CreatedBy);
            Assert.Equal("ABC123", saved.RegistrationNumber);
            Assert.Equal("autoplan", saved.SourceSystem);
            Assert.Equal("Bil", (await db.Vehicles.SingleAsync()).VehicleType);
        }

        using var deleted = await client.DeleteAsync($"/api/vehicle-usage/{id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(0, (await client.GetFromJsonAsync<JsonElement>("/api/vehicle-usage?year=2026")).GetArrayLength());
        var vehicles = await client.GetFromJsonAsync<JsonElement>("/api/vehicles");
        Assert.Equal(1, vehicles.GetArrayLength());
        Assert.Equal("ABC123", vehicles[0].GetProperty("registrationNumber").GetString());
        Assert.Equal("Bil", vehicles[0].GetProperty("vehicleType").GetString());
    }

    private sealed class VehicleApiFactory(string connectionString) : WebApplicationFactory<Program>
    {
        protected override IHost CreateHost(IHostBuilder builder)
        {
            builder.ConfigureHostConfiguration(configuration =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = connectionString
                }));
            return base.CreateHost(builder);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureTestServices(services =>
                services.AddAuthentication(HeaderAuthenticationHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(
                        HeaderAuthenticationHandler.SchemeName, null));
        }
    }
}
