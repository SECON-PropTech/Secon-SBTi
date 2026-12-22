using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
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
        builder.Services.AddControllers().AddApplicationPart(typeof(ProductsController).Assembly);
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
