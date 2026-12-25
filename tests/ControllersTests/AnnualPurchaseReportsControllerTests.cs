using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Services;

namespace tests.ControllersTests;

public class AnnualPurchaseReportsControllerTests
{
    private static readonly Guid UserId = Guid.Parse("40000000-0000-0000-0000-000000000051");

    [Theory]
    [InlineData("")]
    [InlineData("?year=0")]
    [InlineData("?year=10000")]
    [InlineData("?year=text")]
    public async Task Missing_or_invalid_year_returns_400(string query)
    {
        await using var app = await Start();
        using var response = await app.GetTestClient().GetAsync("/api/scope31/annual-report" + query);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_request_returns_401()
    {
        await using var app = await Start(authenticated: false);
        using var response = await app.GetTestClient().GetAsync("/api/scope31/annual-report?year=2024");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(Permission.WritePurchasedGoodsAndServices)]
    [InlineData(Permission.ReadSoldProductUsage)]
    public async Task Request_without_scope_31_read_permission_returns_403(Permission? permission)
    {
        await using var app = await Start(permissions: permission.HasValue ? [permission.Value] : []);
        using var response = await app.GetTestClient().GetAsync("/api/scope31/annual-report?year=2024");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Valid_year_returns_period_and_empty_totals()
    {
        await using var app = await Start();
        var report = await app.GetTestClient()
            .GetFromJsonAsync<AnnualPurchaseReportResponse>("/api/scope31/annual-report?year=2024");
        Assert.NotNull(report);
        Assert.Equal(new DateOnly(2024, 1, 1), report.PeriodFrom);
        Assert.Equal(new DateOnly(2024, 12, 31), report.PeriodTo);
        Assert.Empty(report.Goods);
        Assert.Equal(new AnnualPurchaseTotal("sek", 0, 0), report.Services);
    }

    private static async Task<WebApplication> Start(bool authenticated = true, Permission[]? permissions = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllers().AddApplicationPart(typeof(AnnualPurchaseReportsController).Assembly);
        var databaseName = Guid.NewGuid().ToString();
        builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
        builder.Services.AddScoped<IPurchasedGoodsService, PurchasedGoodsService>();
        builder.Services.AddScoped<IPurchasedServicesService, PurchasedServicesService>();
        builder.Services.AddScoped<AnnualPurchaseReportService>();
        builder.Services.AddScoped<IPermissionService, PermissionService>();
        builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        builder.Services.AddAuthentication("Test").AddScheme<TestAuthenticationOptions, TestAuthentication>(
            "Test", options => options.Authenticated = authenticated);
        builder.Services.AddAuthorization();
        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.AppUsers.Add(new AppUser
            {
                Id = UserId,
                FirstName = "Annual",
                LastName = "Tester",
                CreatedAt = DateTime.UtcNow,
                Roles = [new Role
                {
                    Id = Guid.NewGuid(),
                    Name = "Report reader",
                    RolePermissions = (permissions ?? [Permission.ReadPurchasedGoodsAndServices])
                        .Select(permission => new RolePermission { Permission = permission.ToString() }).ToList()
                }]
            });
            await db.SaveChangesAsync();
        }
        await app.StartAsync();
        return app;
    }

    private sealed class TestAuthenticationOptions : AuthenticationSchemeOptions
    {
        public bool Authenticated { get; set; }
    }

    private sealed class TestAuthentication(
        IOptionsMonitor<TestAuthenticationOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<TestAuthenticationOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() => Task.FromResult(
            Options.Authenticated
                ? AuthenticateResult.Success(new AuthenticationTicket(
                    new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, UserId.ToString())], Scheme.Name)), Scheme.Name))
                : AuthenticateResult.NoResult());
    }
}
