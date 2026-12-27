using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Services;

namespace tests.ControllersTests;

/// <summary>
/// Sends HTTP requests to /api/vehicles, so login, permissions and validation run like in the real API.
/// </summary>
public class VehiclesControllerTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
    [InlineData(true, "WriteVehicles", HttpStatusCode.Forbidden)]
    [InlineData(true, "ReadVehicles", HttpStatusCode.OK)]
    public async Task GetAll_requires_ReadVehicles(bool loggedIn, string? permission, HttpStatusCode expectedStatus)
    {
        await using var app = await StartApi(permission);
        using var client = CreateClient(app, loggedIn);

        using var response = await client.GetAsync("/api/vehicles");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_returns_vehicles_sorted_by_registration_number()
    {
        await using var app = await StartApi(
            "ReadVehicles",
            new Vehicle { RegistrationNumber = "DEF456" },
            new Vehicle { RegistrationNumber = "ABC123", VehicleType = "Bil" });
        using var client = CreateClient(app);

        var vehicles = await client.GetFromJsonAsync<JsonElement>("/api/vehicles");

        Assert.Equal(
            """[{"registrationNumber":"ABC123","vehicleType":"Bil"},{"registrationNumber":"DEF456","vehicleType":null}]""",
            vehicles.GetRawText());
    }

    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
    [InlineData(true, "ReadVehicles", HttpStatusCode.Forbidden)]
    [InlineData(true, "WriteVehicles", HttpStatusCode.Created)]
    public async Task Create_requires_WriteVehicles(bool loggedIn, string? permission, HttpStatusCode expectedStatus)
    {
        await using var app = await StartApi(permission);
        using var client = CreateClient(app, loggedIn);

        using var response = await client.PostAsJsonAsync("/api/vehicles", new { registrationNumber = "ABC123" });

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Theory]
    [InlineData("ABC123", "ABC123")]
    [InlineData("ABC12D", "ABC12D")]
    [InlineData(" abc 12d ", "ABC12D")]
    [InlineData("abc-123", "ABC123")]
    [InlineData("abc\u2013123", "ABC123")]
    [InlineData("abc\u2011123", "ABC123")]
    [InlineData("abc\u00a0123\t", "ABC123")]
    [InlineData("abc\u200b123", "ABC123")]
    [InlineData("abc\u2212123", "ABC123")]
    [InlineData("abc.123", "ABC123")]
    public async Task Create_saves_number_in_upper_case_with_only_letters_and_digits(string sent, string saved)
    {
        await using var app = await StartApi("WriteVehicles");
        using var client = CreateClient(app);

        using var response = await client.PostAsJsonAsync("/api/vehicles", new { registrationNumber = sent });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(saved, (await SavedVehicles(app)).Single().RegistrationNumber);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"registrationNumber":null}""")]
    [InlineData("""{"registrationNumber":""}""")]
    [InlineData("""{"registrationNumber":"   "}""")]
    [InlineData("""{"registrationNumber":" - "}""")]
    [InlineData("""{"registrationNumber":"\u200b"}""")]
    public async Task Create_rejects_vehicle_without_registration_number(string json)
    {
        await using var app = await StartApi("WriteVehicles");
        using var client = CreateClient(app);

        using var response = await client.PostAsync(
            "/api/vehicles", new StringContent(json, Encoding.UTF8, "application/json"));

        await AssertFieldError(response, "registrationNumber", "Ange ett registreringsnummer.");
        Assert.Empty(await SavedVehicles(app));
    }

    [Fact]
    public async Task Create_rejects_registration_number_over_20_characters()
    {
        await using var app = await StartApi("WriteVehicles");
        using var client = CreateClient(app);

        using var response = await client.PostAsJsonAsync(
            "/api/vehicles", new { registrationNumber = new string('A', 21) });

        await AssertFieldError(
            response, "registrationNumber", "Registreringsnumret får vara högst 20 tecken.");
        Assert.Empty(await SavedVehicles(app));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Bil")]
    [InlineData("Skåpbil")]
    [InlineData("Buss")]
    [InlineData("Lastbil")]
    [InlineData("Grävmaskin")]
    public async Task Create_saves_vehicle_type(string? vehicleType)
    {
        await using var app = await StartApi("WriteVehicles");
        using var client = CreateClient(app);

        using var response = await client.PostAsJsonAsync(
            "/api/vehicles", new { registrationNumber = "ABC123", vehicleType });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(vehicleType, (await SavedVehicles(app)).Single().VehicleType);
    }

    [Theory]
    [InlineData("Båt")]
    [InlineData("bil")]
    [InlineData("")]
    public async Task Create_rejects_unknown_vehicle_type(string vehicleType)
    {
        await using var app = await StartApi("WriteVehicles");
        using var client = CreateClient(app);

        using var response = await client.PostAsJsonAsync(
            "/api/vehicles", new { registrationNumber = "ABC123", vehicleType });

        await AssertFieldError(
            response, "vehicleType", "Välj Bil, Skåpbil, Buss, Lastbil eller Grävmaskin.");
        Assert.Empty(await SavedVehicles(app));
    }

    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
    [InlineData(true, "ReadVehicles", HttpStatusCode.Forbidden)]
    [InlineData(true, "WriteVehicles", HttpStatusCode.NoContent)]
    public async Task UpdateType_requires_WriteVehicles(bool loggedIn, string? permission, HttpStatusCode expectedStatus)
    {
        await using var app = await StartApi(permission,
            new Vehicle { RegistrationNumber = "ABC123", VehicleType = "Bil" });
        using var client = CreateClient(app, loggedIn);

        using var response = await client.PutAsJsonAsync("/api/vehicles/ABC123/type", new { vehicleType = "Buss" });

        Assert.Equal(expectedStatus, response.StatusCode);
        var saved = Assert.Single(await SavedVehicles(app));
        Assert.Equal(expectedStatus == HttpStatusCode.NoContent ? "Buss" : "Bil", saved.VehicleType);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Bil")]
    [InlineData("Skåpbil")]
    [InlineData("Buss")]
    [InlineData("Lastbil")]
    [InlineData("Grävmaskin")]
    public async Task UpdateType_only_changes_the_vehicle_type(string? vehicleType)
    {
        await using var app = await StartApi("WriteVehicles",
            new Vehicle { RegistrationNumber = "ABC123", VehicleType = "Bil", FuelType = "Diesel" });
        using var client = CreateClient(app);

        using var response = await client.PutAsJsonAsync("/api/vehicles/abc-123/type",
            new { vehicleType, registrationNumber = "DEF456", fuelType = "El" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = Assert.Single(await SavedVehicles(app));
        Assert.Equal("ABC123", saved.RegistrationNumber);
        Assert.Equal(vehicleType, saved.VehicleType);
        Assert.Equal("Diesel", saved.FuelType);
    }

    [Theory]
    [InlineData("Båt")]
    [InlineData("bil")]
    [InlineData("")]
    public async Task UpdateType_rejects_unknown_vehicle_type(string vehicleType)
    {
        await using var app = await StartApi("WriteVehicles",
            new Vehicle { RegistrationNumber = "ABC123", VehicleType = "Bil" });
        using var client = CreateClient(app);

        using var response = await client.PutAsJsonAsync("/api/vehicles/ABC123/type", new { vehicleType });

        await AssertFieldError(response, "vehicleType", "Välj Bil, Skåpbil, Buss, Lastbil eller Grävmaskin.");
        Assert.Equal("Bil", Assert.Single(await SavedVehicles(app)).VehicleType);
    }

    [Fact]
    public async Task UpdateType_rejects_missing_vehicle_type()
    {
        await using var app = await StartApi("WriteVehicles",
            new Vehicle { RegistrationNumber = "ABC123", VehicleType = "Bil" });
        using var client = CreateClient(app);

        using var response = await client.PutAsJsonAsync("/api/vehicles/ABC123/type", new Dictionary<string, object?>());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Bil", Assert.Single(await SavedVehicles(app)).VehicleType);
    }

    [Fact]
    public async Task UpdateType_rejects_unknown_registration_number()
    {
        await using var app = await StartApi("WriteVehicles",
            new Vehicle { RegistrationNumber = "ABC123", VehicleType = "Bil" });
        using var client = CreateClient(app);

        using var response = await client.PutAsJsonAsync("/api/vehicles/DEF456/type", new { vehicleType = "Buss" });

        await AssertFieldError(response, "registrationNumber", "Fordonet finns inte.");
        Assert.Equal("ABC123", Assert.Single(await SavedVehicles(app)).RegistrationNumber);
        Assert.Equal("Bil", Assert.Single(await SavedVehicles(app)).VehicleType);
    }

    private static async Task AssertFieldError(HttpResponseMessage response, string field, string message)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal([message], problem!.Errors[field]);
    }

    private static async Task<List<Vehicle>> SavedVehicles(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Vehicles.ToListAsync();
    }

    private static HttpClient CreateClient(WebApplication app, bool loggedIn = true)
    {
        var client = app.GetTestClient();

        if (loggedIn)
        {
            client.DefaultRequestHeaders.Add(HeaderAuthenticationHandler.UserHeader, UserId.ToString());
        }

        return client;
    }

    private static async Task<WebApplication> StartApi(string? permission, params Vehicle[] vehicles)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        var databaseName = Guid.NewGuid().ToString();
        builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
        builder.Services.AddScoped<IPermissionService, PermissionService>();
        builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        // Same as Program.cs: field names in validation errors follow the JSON names.
        builder.Services
            .AddControllers(options =>
                options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()))
            .AddApplicationPart(typeof(ProductsController).Assembly);
        builder.Services
            .AddAuthentication(HeaderAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(
                HeaderAuthenticationHandler.SchemeName, null);
        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        using (var scope = app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var role = new Role { Id = Guid.NewGuid(), Name = "Test role" };

            if (permission is not null)
            {
                role.RolePermissions.Add(new RolePermission { Permission = permission });
            }

            dbContext.AppUsers.Add(new AppUser
            {
                Id = UserId,
                FirstName = "Test",
                LastName = "User",
                Email = "vehicles@example.test",
                CreatedAt = DateTime.UtcNow,
                Roles = [role]
            });
            dbContext.Vehicles.AddRange(vehicles);
            await dbContext.SaveChangesAsync();
        }

        await app.StartAsync();

        return app;
    }
}
