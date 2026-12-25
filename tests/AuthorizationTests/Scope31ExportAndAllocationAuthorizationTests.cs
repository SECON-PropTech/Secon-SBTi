using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Models;
using SeconSbtiBackend.Services;
using tests.ControllersTests;

namespace tests.AuthorizationTests;

public class Scope31ExportAndAllocationAuthorizationTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.Parse("40000000-0000-0000-0000-000000000132");
    private static readonly Guid CategoryId = Guid.NewGuid();

    public static IEnumerable<object[]> AuthorizationCases()
    {
        (string Method, string Path)[] endpoints =
        [
            ("GET", "/api/scope31/atmoz-export/goods?year=2026"),
            ("GET", "/api/supplier-category-allocations/suppliers"),
            ("GET", "/api/supplier-category-allocations/categories"),
            ("GET", $"/api/supplier-category-allocations/{SupplierId}"),
            ("PUT", $"/api/supplier-category-allocations/{SupplierId}")
        ];
        (bool LoggedIn, Permission? Permission)[] users =
        [
            (false, null),
            (true, null),
            (true, Permission.ReadSoldProductUsage),
            (true, Permission.ReadPurchasedGoodsAndServices),
            (true, Permission.WritePurchasedGoodsAndServices)
        ];

        foreach (var endpoint in endpoints)
        foreach (var user in users)
        {
            var requiredPermission = endpoint.Method == "PUT" ? Permission.WritePurchasedGoodsAndServices : Permission.ReadPurchasedGoodsAndServices;
            var expectedStatus = !user.LoggedIn ? HttpStatusCode.Unauthorized
                : user.Permission == requiredPermission ? HttpStatusCode.OK : HttpStatusCode.Forbidden;
            yield return [endpoint.Method, endpoint.Path, user.LoggedIn, user.Permission!, expectedStatus];
        }
    }

    [Theory]
    [MemberData(nameof(AuthorizationCases))]
    public async Task Endpoints_require_authentication_and_the_correct_scope_permission(
        string method, string path, bool loggedIn, Permission? permission, HttpStatusCode expectedStatus)
    {
        await using var app = await StartApi(permission);
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (loggedIn)
            request.Headers.Add(HeaderAuthenticationHandler.UserHeader, UserId.ToString());
        if (method == "PUT")
            request.Content = JsonContent.Create(new UpdateSupplierCategoryAllocationsRequest
            {
                Allocations = [new SupplierCategoryAllocationRequest { PurchaseCategoryId = CategoryId, Share = 1m }]
            });

        using var response = await client.SendAsync(request);

        Assert.Equal(expectedStatus, response.StatusCode);
        var exportService = app.Services.GetRequiredService<IAtmozExportService>();
        var allocationService = app.Services.GetRequiredService<ISupplierCategoryAllocationService>();
        var serviceCalls = exportService.ReceivedCalls().Count() + allocationService.ReceivedCalls().Count();
        Assert.Equal(expectedStatus == HttpStatusCode.OK ? 1 : 0, serviceCalls);
    }

    private static async Task<WebApplication> StartApi(Permission? permission)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        var databaseName = Guid.NewGuid().ToString();
        builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
        builder.Services.AddScoped<IPermissionService, PermissionService>();
        builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        builder.Services.AddControllers().AddApplicationPart(typeof(AtmozExportsController).Assembly);
        builder.Services.AddAuthentication(HeaderAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(HeaderAuthenticationHandler.SchemeName, null);
        builder.Services.AddAuthorization();

        var exportService = Substitute.For<IAtmozExportService>();
        exportService.GetPurchasedGoodsAsync(2026, Arg.Any<CancellationToken>())
            .Returns(new AtmozPurchasedGoodsExportResponse(2026, []));
        builder.Services.AddSingleton(exportService);

        var allocationService = Substitute.For<ISupplierCategoryAllocationService>();
        allocationService.GetSuppliersAsync(null, Arg.Any<CancellationToken>())
            .Returns(new List<SupplierResponse> { new(SupplierId, "Test supplier") });
        allocationService.GetCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns(new List<PurchaseCategoryResponse> { new(CategoryId, "Test category") });
        var allocations = new List<SupplierCategoryAllocationResponse> { new(CategoryId, "Test category", 1m) };
        allocationService.GetAsync(SupplierId, Arg.Any<CancellationToken>())
            .Returns(SupplierCategoryAllocationResult.Success(allocations));
        allocationService.UpdateAsync(SupplierId, Arg.Any<UpdateSupplierCategoryAllocationsRequest>(), Arg.Any<CancellationToken>())
            .Returns(SupplierCategoryAllocationResult.Success(allocations));
        builder.Services.AddSingleton(allocationService);

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var role = new Role { Id = Guid.NewGuid(), Name = "Test role" };
            if (permission.HasValue)
                role.RolePermissions.Add(new RolePermission { Permission = permission.Value.ToString() });
            db.AppUsers.Add(new AppUser
            {
                Id = UserId,
                FirstName = "Test",
                LastName = "User",
                Email = "scope31@example.test",
                CreatedAt = DateTime.UtcNow,
                Roles = [role]
            });
            await db.SaveChangesAsync();
        }
        await app.StartAsync();
        return app;
    }
}
