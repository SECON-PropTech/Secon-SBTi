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
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Models;
using tests.ControllersTests;
using tests.IntegrationTests.PostgresTests.Infrastructure;

namespace tests.IntegrationTests.Vehicles;

[Collection("db")]
public class AtmozVehicleExportTests(PostgresFixture fixture)
{
    private const string Endpoint = "/api/vehicles/atmoz-export";

    [Fact]
    public async Task Export_sums_the_calendar_year_including_both_boundaries_without_rounding()
    {
        await using var api = await StartApi();
        await api.Seed(
            Usage(new DateOnly(2024, 12, 31), 999m),
            Usage(new DateOnly(2025, 1, 1), 10.125m),
            Usage(new DateOnly(2025, 6, 15), 1.1234m),
            Usage(new DateOnly(2025, 12, 31), 20.375m),
            Usage(new DateOnly(2026, 1, 1), 999m));

        var result = await api.Client.GetFromJsonAsync<JsonElement>(Endpoint + "?year=2025");
        Assert.Equal(2025, result.GetProperty("year").GetInt32());
        var row = Assert.Single(result.GetProperty("rows").EnumerateArray());
        Assert.Equal(31.6234m, row.GetProperty("activityData").GetDecimal());
        Assert.Equal("Secon", row.GetProperty("orgLevel1").GetString());
        Assert.Equal("ABC123", row.GetProperty("orgLevel2").GetString());
        Assert.Equal("OK-Q8", row.GetProperty("orgLevel3").GetString());
        Assert.Equal("Sverige", row.GetProperty("country").GetString());
        Assert.Equal("Lastbil", row.GetProperty("vehicleType").GetString());
        Assert.Equal("Diesel", row.GetProperty("fuelType").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("energyOrigin").ValueKind);
        Assert.Equal("liter", row.GetProperty("unit").GetString());
        Assert.Equal("Uppmätt", row.GetProperty("measuredOrEstimated").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("comment").ValueKind);
        Assert.Equal(new[] { "orgLevel1", "orgLevel2", "orgLevel3", "country", "vehicleType", "fuelType",
            "energyOrigin", "activityData", "unit", "measuredOrEstimated", "comment" },
            row.EnumerateObject().Select(property => property.Name));
    }

    [Theory]
    [InlineData("fuel")]
    [InlineData("unit")]
    [InlineData("origin")]
    [InlineData("quality")]
    public async Task Export_never_combines_different_fuel_units_origins_or_quality(string dimension)
    {
        await using var api = await StartApi();
        var first = Usage(new DateOnly(2025, 1, 1), 1m);
        var second = Usage(new DateOnly(2025, 12, 31), 2m);
        switch (dimension)
        {
            case "fuel": second.FuelType = "Bensin"; break;
            // Legacy/imported units must remain separate even when they do not match the manual form's fuel/unit pair.
            case "unit": second.Unit = "kWh"; break;
            case "origin":
                first.FuelType = second.FuelType = "El";
                first.Unit = second.Unit = "kWh";
                first.EnergyOrigin = "Vindkraft";
                second.EnergyOrigin = "Solel";
                break;
            case "quality": second.MeasurementQuality = "estimated"; break;
        }
        await api.Seed(first, second);

        var rows = await api.Rows();
        Assert.Equal(2, rows.Length);
        Assert.Equal(new[] { 1m, 2m }, rows.Select(row => row.GetProperty("activityData").GetDecimal()).Order());
        var field = dimension switch
        {
            "fuel" => "fuelType", "unit" => "unit", "origin" => "energyOrigin", _ => "measuredOrEstimated"
        };
        var expected = dimension switch
        {
            "fuel" => new[] { "Bensin", "Diesel" }, "unit" => ["kWh", "liter"],
            "origin" => ["Solel", "Vindkraft"], _ => ["Uppmätt", "Uppskattat"]
        };
        Assert.Equal(expected, rows.Select(row => row.GetProperty(field).GetString()).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Export_preserves_separate_OKQ8_Autoplan_and_missing_sources()
    {
        await using var api = await StartApi();
        var okq8 = Usage(new DateOnly(2025, 1, 1), 1m);
        var autoplan = Usage(new DateOnly(2025, 2, 1), 2m);
        autoplan.SourceSystem = "autoplan";
        var manual = Usage(new DateOnly(2025, 3, 1), 3m);
        manual.SourceSystem = null;
        await api.Seed(okq8, autoplan, manual);

        var rows = await api.Rows();
        Assert.Equal(3, rows.Length);
        Assert.Equal(1m, Assert.Single(rows, row => row.GetProperty("orgLevel3").GetString() == "OK-Q8")
            .GetProperty("activityData").GetDecimal());
        Assert.Equal(2m, Assert.Single(rows, row => row.GetProperty("orgLevel3").GetString() == "Autoplan")
            .GetProperty("activityData").GetDecimal());
        Assert.Equal(3m, Assert.Single(rows, row => row.GetProperty("orgLevel3").ValueKind == JsonValueKind.Null)
            .GetProperty("activityData").GetDecimal());
    }

    [Fact]
    public async Task Export_joins_trimmed_distinct_comments_in_date_order_and_escapes_Excel_formulas()
    {
        await using var api = await StartApi();
        var last = Usage(new DateOnly(2025, 12, 31), 2m);
        last.Comment = " Sista ";
        var first = Usage(new DateOnly(2025, 1, 1), 1m);
        first.Comment = " =1+1 ";
        var repeated = Usage(new DateOnly(2025, 2, 1), 1m);
        repeated.Comment = "=1+1";
        var blank = Usage(new DateOnly(2025, 3, 1), 1m);
        blank.Comment = "   ";
        await api.Seed(last, first, repeated, blank);

        Assert.Equal("'=1+1; Sista", Assert.Single(await api.Rows()).GetProperty("comment").GetString());
    }

    [Fact]
    public async Task Export_leaves_unknown_vehicle_type_empty_and_removes_registration_spaces()
    {
        await using var api = await StartApi();
        var usage = Usage(new DateOnly(2025, 6, 1), 1m);
        usage.RegistrationNumber = "ABC 123";
        await api.Seed(usage);
        await using (var db = api.CreateDb())
        {
            (await db.Vehicles.SingleAsync()).VehicleType = null;
            await db.SaveChangesAsync();
        }

        var row = Assert.Single(await api.Rows());
        Assert.Equal("ABC123", row.GetProperty("orgLevel2").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("vehicleType").ValueKind);
    }

    [Fact]
    public async Task Export_orders_vehicles_by_registration_without_combining_them()
    {
        await using var api = await StartApi();
        var last = Usage(new DateOnly(2025, 1, 1), 2m);
        last.RegistrationNumber = "XYZ999";
        await api.Seed(last, Usage(new DateOnly(2025, 12, 31), 1m));

        Assert.Equal(new[] { "ABC123", "XYZ999" },
            (await api.Rows()).Select(row => row.GetProperty("orgLevel2").GetString()));
    }

    [Fact]
    public async Task Export_returns_no_rows_for_an_empty_year_and_keeps_a_registered_zero()
    {
        await using var api = await StartApi();
        await api.Seed(Usage(new DateOnly(2025, 6, 1), 0m));
        Assert.Empty(await api.Rows(2024));
        Assert.Equal(0m, Assert.Single(await api.Rows()).GetProperty("activityData").GetDecimal());
    }

    [Theory]
    [InlineData("")]
    [InlineData("?year=text")]
    [InlineData("?year=1999")]
    [InlineData("?year=2101")]
    public async Task Export_rejects_missing_or_invalid_year(string query)
    {
        await using var api = await StartApi();
        using var response = await api.Client.GetAsync(Endpoint + query);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(false, null, HttpStatusCode.Unauthorized)]
    [InlineData(true, null, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.WriteVehicles, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.ReadPurchasedGoodsAndServices, HttpStatusCode.Forbidden)]
    [InlineData(true, Permission.ReadVehicles, HttpStatusCode.OK)]
    public async Task Export_requires_vehicle_read_permission(bool loggedIn, Permission? permission, HttpStatusCode expected)
    {
        await using var api = await StartApi(permission, loggedIn);
        using var response = await api.Client.GetAsync(Endpoint + "?year=2025");
        Assert.Equal(expected, response.StatusCode);
    }

    private static VehicleUsage Usage(DateOnly date, decimal value) => new()
    {
        Id = Guid.NewGuid(), RegistrationNumber = "ABC123", Date = date, Value = value,
        FuelType = "Diesel", Unit = "liter", MeasurementQuality = "measured", SourceSystem = "okq8"
    };

    private async Task<TestApi> StartApi(Permission? permission = Permission.ReadVehicles, bool loggedIn = true)
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await PostgresFixture.ApplyMigrationsAsync(connectionString);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connectionString).Options;
        var userId = Guid.NewGuid();
        await using (var db = new ApplicationDbContext(options))
        {
            var role = new Role { Name = "Vehicle export test" };
            if (permission.HasValue)
                role.RolePermissions.Add(new RolePermission { Permission = permission.Value.ToString() });
            db.AppUsers.Add(new AppUser
            {
                Id = userId, FirstName = "Test", LastName = "User", Email = "vehicle-export@example.test", Roles = [role]
            });
            await db.SaveChangesAsync();
        }
        var factory = new VehicleExportApiFactory(connectionString);
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        if (loggedIn) client.DefaultRequestHeaders.Add(HeaderAuthenticationHandler.UserHeader, userId.ToString());
        return new TestApi(factory, client, options, userId);
    }

    private sealed class TestApi(VehicleExportApiFactory factory, HttpClient client,
        DbContextOptions<ApplicationDbContext> options, Guid userId) : IAsyncDisposable
    {
        public HttpClient Client => client;
        public ApplicationDbContext CreateDb() => new(options);

        public async Task Seed(params VehicleUsage[] usages)
        {
            await using var db = CreateDb();
            foreach (var registration in usages.Select(usage => usage.RegistrationNumber!).Distinct())
                db.Vehicles.Add(new Vehicle { RegistrationNumber = registration, VehicleType = "Lastbil" });
            foreach (var usage in usages) usage.CreatedBy = userId;
            db.VehicleUsages.AddRange(usages);
            await db.SaveChangesAsync();
        }

        public async Task<JsonElement[]> Rows(int year = 2025)
        {
            var result = await client.GetFromJsonAsync<JsonElement>($"{Endpoint}?year={year}");
            return result.GetProperty("rows").EnumerateArray().ToArray();
        }

        public async ValueTask DisposeAsync()
        {
            client.Dispose();
            await factory.DisposeAsync();
        }
    }

    private sealed class VehicleExportApiFactory(string connectionString) : WebApplicationFactory<Program>
    {
        protected override IHost CreateHost(IHostBuilder builder)
        {
            builder.ConfigureHostConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connectionString }));
            return base.CreateHost(builder);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.ConfigureTestServices(services =>
            services.AddAuthentication(HeaderAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(HeaderAuthenticationHandler.SchemeName, null));
    }
}
