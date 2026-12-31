using System.Net;
using System.Net.Http.Json;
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

public class VehicleUsageControllerTests
{
    private const string Route = "/api/vehicle-usage";
    private static readonly Guid UserId = Guid.NewGuid();

    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
    [InlineData(true, "WriteVehicles", HttpStatusCode.Forbidden)]
    [InlineData(true, "ReadVehicles", HttpStatusCode.OK)]
    public async Task Get_requires_ReadVehicles(bool loggedIn, string? permission, HttpStatusCode expected)
    {
        await using var app = await StartApi(permission);
        using var client = CreateClient(app, loggedIn);

        using var response = await client.GetAsync($"{Route}?year=2025");

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
    [InlineData(true, "ReadVehicles", HttpStatusCode.Forbidden)]
    [InlineData(true, "WriteVehicles", HttpStatusCode.Created)]
    public async Task Create_requires_WriteVehicles(bool loggedIn, string? permission, HttpStatusCode expected)
    {
        await using var app = await StartApi(permission);
        using var client = CreateClient(app, loggedIn);

        using var response = await client.PostAsJsonAsync(Route, ValidRequest());

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(expected == HttpStatusCode.Created ? 1 : 0, (await SavedRows(app)).Count);
    }

    [Fact]
    public async Task Create_saves_zero_and_the_logged_in_user()
    {
        await using var app = await StartApi("WriteVehicles");
        using var client = CreateClient(app);
        var request = ValidRequest();
        request["registrationNumber"] = "abc-123";
        request["value"] = 0;
        request["measurementQuality"] = "estimated";
        request["comment"] = "Endast tjänstekörning.";
        request["sourceSystem"] = "okq8";

        using var response = await client.PostAsJsonAsync(Route, request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var saved = Assert.Single(await SavedRows(app));
        Assert.Equal(saved.Id, body.GetProperty("id").GetGuid());
        Assert.Equal("ABC123", saved.RegistrationNumber);
        Assert.Equal("Diesel", saved.FuelType);
        Assert.Equal(new DateOnly(2025, 6, 15), saved.Date);
        Assert.Equal(0m, saved.Value);
        Assert.Equal("liter", saved.Unit);
        Assert.Equal("estimated", saved.MeasurementQuality);
        Assert.Equal("Endast tjänstekörning.", saved.Comment);
        Assert.Equal("okq8", saved.SourceSystem);
        Assert.Equal(UserId, saved.CreatedBy);
        Assert.Null(saved.EnergyOrigin);
        Assert.Null(saved.ImportBatchId);
        Assert.Null(saved.SourceRecordId);
    }

    [Theory]
    [InlineData("registrationNumber")]
    [InlineData("fuelType")]
    [InlineData("date")]
    [InlineData("value")]
    [InlineData("unit")]
    [InlineData("measurementQuality")]
    public async Task Create_rejects_missing_required_field(string field)
    {
        await using var app = await StartApi("WriteVehicles");
        using var client = CreateClient(app);
        var request = ValidRequest();
        request.Remove(field);

        using var response = await client.PostAsJsonAsync(Route, request);

        await AssertFieldError(response, field);
        Assert.Empty(await SavedRows(app));
    }

    [Theory]
    [InlineData("registrationNumber", " ")]
    [InlineData("registrationNumber", "---")]
    [InlineData("registrationNumber", "DEF456")]
    [InlineData("fuelType", "unknown")]
    [InlineData("date", "1999-12-31")]
    [InlineData("date", "2101-01-01")]
    [InlineData("unit", "km")]
    [InlineData("unit", "kWh")]
    [InlineData("measurementQuality", "unknown")]
    [InlineData("sourceSystem", "unknown")]
    [InlineData("energyOrigin", "Vindkraft")]
    public async Task Create_rejects_invalid_fields(string field, string value)
    {
        await using var app = await StartApi("WriteVehicles");
        using var client = CreateClient(app);
        var request = ValidRequest();
        request[field] = value;

        using var response = await client.PostAsJsonAsync(Route, request);

        await AssertFieldError(response, field);
        Assert.Empty(await SavedRows(app));
    }

    [Fact]
    public async Task Create_accepts_a_comment_of_2000_characters_but_not_longer()
    {
        await using var app = await StartApi("WriteVehicles");
        using var client = CreateClient(app);
        var request = ValidRequest();

        request["comment"] = new string('a', 2001);
        using var tooLong = await client.PostAsJsonAsync(Route, request);
        await AssertFieldError(tooLong, "comment");
        Assert.Empty(await SavedRows(app));

        request["comment"] = new string('a', 2000);
        using var longest = await client.PostAsJsonAsync(Route, request);
        Assert.Equal(HttpStatusCode.Created, longest.StatusCode);
    }

    [Fact]
    public async Task Create_rejects_negative_value()
    {
        await using var app = await StartApi("WriteVehicles");
        using var client = CreateClient(app);
        var request = ValidRequest();
        request["value"] = -0.01m;

        using var response = await client.PostAsJsonAsync(Route, request);

        await AssertFieldError(response, "value");
        Assert.Empty(await SavedRows(app));
    }

    [Theory]
    [InlineData("Bensin")]
    [InlineData("Bensinhybrid")]
    [InlineData("Biogas")]
    [InlineData("Diesel")]
    [InlineData("Dieselhybrid")]
    [InlineData("E85")]
    [InlineData("Fordonsgas")]
    [InlineData("HVO")]
    [InlineData("Hybrid")]
    [InlineData("RME")]
    [InlineData("Övrigt")]
    public async Task Create_accepts_Atmoz_fuel_types_in_litres(string fuelType)
    {
        await using var app = await StartApi("WriteVehicles");
        using var client = CreateClient(app);
        var request = ValidRequest();
        request["fuelType"] = fuelType;
        request["value"] = 1.25m;

        using var response = await client.PostAsJsonAsync(Route, request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var saved = Assert.Single(await SavedRows(app));
        Assert.Equal(fuelType, saved.FuelType);
        Assert.Equal(1.25m, saved.Value);
        Assert.Null(saved.Comment);
        Assert.Null(saved.SourceSystem);
    }

    [Theory]
    [InlineData(null, "Ospecificerat")]
    [InlineData("Förnybar ospec.", "Förnybar ospec.")]
    [InlineData("Ospecificerat", "Ospecificerat")]
    [InlineData("Vattenkraft", "Vattenkraft")]
    [InlineData("Vindkraft", "Vindkraft")]
    [InlineData("Solel", "Solel")]
    [InlineData("Kärnkraft", "Kärnkraft")]
    [InlineData("Övrigt", "Övrigt")]
    public async Task Create_saves_electricity_origin(string? origin, string expected)
    {
        await using var app = await StartApi("WriteVehicles");
        using var client = CreateClient(app);
        var request = ValidRequest();
        request["fuelType"] = "El";
        request["unit"] = "kWh";
        request["energyOrigin"] = origin;
        request["sourceSystem"] = "autoplan";

        using var response = await client.PostAsJsonAsync(Route, request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var saved = Assert.Single(await SavedRows(app));
        Assert.Equal("El", saved.FuelType);
        Assert.Equal("kWh", saved.Unit);
        Assert.Equal(expected, saved.EnergyOrigin);
        Assert.Equal("autoplan", saved.SourceSystem);
    }

    [Theory]
    [InlineData("unit", "liter")]
    [InlineData("energyOrigin", "unknown")]
    public async Task Create_rejects_invalid_electricity_fields(string field, string value)
    {
        await using var app = await StartApi("WriteVehicles");
        using var client = CreateClient(app);
        var request = ValidRequest();
        request["fuelType"] = "El";
        request["unit"] = "kWh";
        request[field] = value;

        using var response = await client.PostAsJsonAsync(Route, request);

        await AssertFieldError(response, field);
        Assert.Empty(await SavedRows(app));
    }

    [Theory]
    [InlineData("")]
    [InlineData("?year=1999")]
    [InlineData("?year=2101")]
    public async Task Get_requires_valid_year(string query)
    {
        await using var app = await StartApi("ReadVehicles");
        using var client = CreateClient(app);

        using var response = await client.GetAsync(Route + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_returns_only_rows_in_requested_year_in_date_order()
    {
        await using var app = await StartApi("ReadVehicles");
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.VehicleUsages.AddRange(
                Row(new DateOnly(2025, 12, 31), 10),
                Row(new DateOnly(2024, 12, 31), 99),
                Row(new DateOnly(2025, 1, 1), 0),
                Row(new DateOnly(2026, 1, 1), 99));
            await db.SaveChangesAsync();
        }
        using var client = CreateClient(app);

        var rows = await client.GetFromJsonAsync<JsonElement>($"{Route}?year=2025");

        Assert.Equal(2, rows.GetArrayLength());
        Assert.Equal("2025-01-01", rows[0].GetProperty("date").GetString());
        Assert.Equal(0m, rows[0].GetProperty("value").GetDecimal());
        Assert.Equal("ABC123", rows[0].GetProperty("registrationNumber").GetString());
        Assert.Equal("Diesel", rows[0].GetProperty("fuelType").GetString());
        Assert.Equal("liter", rows[0].GetProperty("unit").GetString());
        Assert.Equal("measured", rows[0].GetProperty("measurementQuality").GetString());
        Assert.Equal(JsonValueKind.Null, rows[0].GetProperty("energyOrigin").ValueKind);
        Assert.Equal("Kommentar", rows[0].GetProperty("comment").GetString());
        Assert.Equal("okq8", rows[0].GetProperty("sourceSystem").GetString());
        Assert.NotEqual(Guid.Empty, rows[0].GetProperty("id").GetGuid());
        Assert.Equal("2025-12-31", rows[1].GetProperty("date").GetString());
        Assert.Equal(10m, rows[1].GetProperty("value").GetDecimal());
    }

    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
    [InlineData(true, "ReadVehicles", HttpStatusCode.Forbidden)]
    [InlineData(true, "WriteVehicles", HttpStatusCode.NoContent)]
    public async Task Update_requires_WriteVehicles(bool loggedIn, string? permission, HttpStatusCode expected)
    {
        await using var app = await StartApi(permission);
        var row = await SeedRow(app);
        using var client = CreateClient(app, loggedIn);

        using var response = await client.PutAsJsonAsync($"{Route}/{row.Id}", ValidRequest());

        Assert.Equal(expected, response.StatusCode);
        var saved = Assert.Single(await SavedRows(app));
        Assert.Equal(expected == HttpStatusCode.NoContent ? 12.5m : row.Value, saved.Value);
    }

    [Fact]
    public async Task Update_saves_editable_fields_without_changing_original_author()
    {
        await using var app = await StartApi("WriteVehicles");
        var row = Row(new DateOnly(2025, 1, 1), 5m);
        row.CreatedBy = Guid.NewGuid();
        row.CreatedAt = new DateTime(2025, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.AppUsers.Add(new AppUser
            {
                Id = row.CreatedBy,
                FirstName = "Original",
                LastName = "Author",
                Email = "author@example.test",
                CreatedAt = row.CreatedAt
            });
            db.Vehicles.Add(new Vehicle { RegistrationNumber = "XYZ789" });
            db.VehicleUsages.Add(row);
            await db.SaveChangesAsync();
        }

        using var client = CreateClient(app);
        var request = ValidRequest();
        request["registrationNumber"] = "xyz-789";
        request["fuelType"] = "El";
        request["unit"] = "kWh";
        request["value"] = 0;
        request["measurementQuality"] = "estimated";
        request["comment"] = "Korrigerad förbrukning";
        request["sourceSystem"] = "autoplan";
        request["createdBy"] = UserId;

        using var response = await client.PutAsJsonAsync($"{Route}/{row.Id}", request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = Assert.Single(await SavedRows(app));
        Assert.Equal(row.Id, saved.Id);
        Assert.Equal("XYZ789", saved.RegistrationNumber);
        Assert.Equal("El", saved.FuelType);
        Assert.Equal("Ospecificerat", saved.EnergyOrigin);
        Assert.Equal(new DateOnly(2025, 6, 15), saved.Date);
        Assert.Equal(0m, saved.Value);
        Assert.Equal("kWh", saved.Unit);
        Assert.Equal("estimated", saved.MeasurementQuality);
        Assert.Equal("Korrigerad förbrukning", saved.Comment);
        Assert.Equal("autoplan", saved.SourceSystem);
        Assert.Equal(row.CreatedBy, saved.CreatedBy);
        Assert.Equal(row.CreatedAt, saved.CreatedAt);
    }

    [Fact]
    public async Task Update_clears_optional_fields_when_switching_from_electricity()
    {
        await using var app = await StartApi("WriteVehicles");
        var row = Row(new DateOnly(2025, 1, 1), 5m);
        row.FuelType = "El";
        row.Unit = "kWh";
        row.EnergyOrigin = "Vindkraft";
        await SeedRow(app, row);
        using var client = CreateClient(app);

        using var response = await client.PutAsJsonAsync($"{Route}/{row.Id}", ValidRequest());

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = Assert.Single(await SavedRows(app));
        Assert.Equal("Diesel", saved.FuelType);
        Assert.Equal("liter", saved.Unit);
        Assert.Null(saved.EnergyOrigin);
        Assert.Null(saved.Comment);
        Assert.Null(saved.SourceSystem);
    }

    [Theory]
    [InlineData("registrationNumber")]
    [InlineData("fuelType")]
    [InlineData("date")]
    [InlineData("value")]
    [InlineData("unit")]
    [InlineData("measurementQuality")]
    public async Task Update_rejects_missing_required_field(string field)
    {
        await using var app = await StartApi("WriteVehicles");
        var row = await SeedRow(app);
        using var client = CreateClient(app);
        var request = ValidRequest();
        request.Remove(field);

        using var response = await client.PutAsJsonAsync($"{Route}/{row.Id}", request);

        await AssertFieldError(response, field);
        await AssertRowUnchanged(app, row);
    }

    [Theory]
    [InlineData("registrationNumber", "DEF456")]
    [InlineData("registrationNumber", "---")]
    [InlineData("fuelType", "unknown")]
    [InlineData("date", "1999-12-31")]
    [InlineData("unit", "km")]
    [InlineData("unit", "kWh")]
    [InlineData("measurementQuality", "unknown")]
    [InlineData("sourceSystem", "unknown")]
    [InlineData("energyOrigin", "Vindkraft")]
    public async Task Update_rejects_invalid_fields(string field, string value)
    {
        await using var app = await StartApi("WriteVehicles");
        var row = await SeedRow(app);
        using var client = CreateClient(app);
        var request = ValidRequest();
        request[field] = value;

        using var response = await client.PutAsJsonAsync($"{Route}/{row.Id}", request);

        await AssertFieldError(response, field);
        await AssertRowUnchanged(app, row);
    }

    [Fact]
    public async Task Update_rejects_negative_value()
    {
        await using var app = await StartApi("WriteVehicles");
        var row = await SeedRow(app);
        using var client = CreateClient(app);
        var request = ValidRequest();
        request["value"] = -0.01m;

        using var response = await client.PutAsJsonAsync($"{Route}/{row.Id}", request);

        await AssertFieldError(response, "value");
        await AssertRowUnchanged(app, row);
    }

    [Fact]
    public async Task Update_returns_404_for_unknown_row()
    {
        await using var app = await StartApi("WriteVehicles");
        var row = await SeedRow(app);
        using var client = CreateClient(app);

        using var response = await client.PutAsJsonAsync($"{Route}/{Guid.NewGuid()}", ValidRequest());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertRowUnchanged(app, row);
    }

    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
    [InlineData(true, "ReadVehicles", HttpStatusCode.Forbidden)]
    [InlineData(true, "WriteVehicles", HttpStatusCode.NoContent)]
    public async Task Delete_requires_WriteVehicles(bool loggedIn, string? permission, HttpStatusCode expected)
    {
        await using var app = await StartApi(permission);
        var row = await SeedRow(app);
        var other = await SeedRow(app);
        using var client = CreateClient(app, loggedIn);

        using var response = await client.DeleteAsync($"{Route}/{row.Id}");

        Assert.Equal(expected, response.StatusCode);
        var saved = await SavedRows(app);
        Assert.Contains(saved, usage => usage.Id == other.Id);
        Assert.Equal(expected == HttpStatusCode.NoContent ? 1 : 2, saved.Count);
    }

    [Fact]
    public async Task Delete_returns_404_for_unknown_row()
    {
        await using var app = await StartApi("WriteVehicles");
        var row = await SeedRow(app);
        using var client = CreateClient(app);

        using var response = await client.DeleteAsync($"{Route}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertRowUnchanged(app, row);
    }

    private static async Task<VehicleUsage> SeedRow(WebApplication app, VehicleUsage? row = null)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        row ??= Row(new DateOnly(2025, 1, 1), 5m);
        db.VehicleUsages.Add(row);
        await db.SaveChangesAsync();
        return row;
    }

    private static async Task AssertRowUnchanged(WebApplication app, VehicleUsage expected)
    {
        var actual = Assert.Single(await SavedRows(app));
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal(expected.RegistrationNumber, actual.RegistrationNumber);
        Assert.Equal(expected.FuelType, actual.FuelType);
        Assert.Equal(expected.EnergyOrigin, actual.EnergyOrigin);
        Assert.Equal(expected.Date, actual.Date);
        Assert.Equal(expected.Value, actual.Value);
        Assert.Equal(expected.Unit, actual.Unit);
        Assert.Equal(expected.MeasurementQuality, actual.MeasurementQuality);
        Assert.Equal(expected.Comment, actual.Comment);
        Assert.Equal(expected.SourceSystem, actual.SourceSystem);
        Assert.Equal(expected.CreatedBy, actual.CreatedBy);
        Assert.Equal(expected.CreatedAt, actual.CreatedAt);
    }

    private static VehicleUsage Row(DateOnly date, decimal value) => new()
    {
        RegistrationNumber = "ABC123",
        Date = date,
        FuelType = "Diesel",
        Value = value,
        Unit = "liter",
        MeasurementQuality = "measured",
        Comment = "Kommentar",
        SourceSystem = "okq8",
        CreatedBy = UserId
    };

    private static Dictionary<string, object?> ValidRequest() => new()
    {
        ["registrationNumber"] = "ABC123",
        ["fuelType"] = "Diesel",
        ["date"] = "2025-06-15",
        ["value"] = 12.5m,
        ["unit"] = "liter",
        ["measurementQuality"] = "measured"
    };

    private static async Task AssertFieldError(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotEmpty(problem!.Errors[field]);
    }

    private static async Task<List<VehicleUsage>> SavedRows(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().VehicleUsages.ToListAsync();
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

    private static async Task<WebApplication> StartApi(string? permission)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        var databaseName = Guid.NewGuid().ToString();
        builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
        builder.Services.AddScoped<IPermissionService, PermissionService>();
        builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        builder.Services.AddControllers(options =>
                options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()))
            .AddApplicationPart(typeof(VehiclesController).Assembly);
        builder.Services.AddAuthentication(HeaderAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(
                HeaderAuthenticationHandler.SchemeName, null);
        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var role = new Role { Id = Guid.NewGuid(), Name = "Test role" };
            if (permission is not null)
            {
                role.RolePermissions.Add(new RolePermission { Permission = permission });
            }
            db.AppUsers.Add(new AppUser
            {
                Id = UserId,
                FirstName = "Test",
                LastName = "User",
                Email = "vehicle-usage@example.test",
                CreatedAt = DateTime.UtcNow,
                Roles = [role]
            });
            db.Vehicles.Add(new Vehicle { RegistrationNumber = "ABC123" });
            await db.SaveChangesAsync();
        }
        await app.StartAsync();
        return app;
    }
}
