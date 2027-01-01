using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

using Scalar.AspNetCore;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Importing.Autoplan;
using SeconSbtiBackend.Importing.ImportBatches;
using SeconSbtiBackend.Importing.Mobigo;
using SeconSbtiBackend.Importing.VismaGoods;
using SeconSbtiBackend.Importing.VismaServices;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Services;
using SeconSbtiBackend.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IPurchasedGoodsService, PurchasedGoodsService>();
builder.Services.AddScoped<AnnualPurchaseReportService>();
builder.Services.AddScoped<IAtmozExportService, AtmozExportService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();
builder.Services.AddScoped<IAuthorizationHandler, AnyPermissionHandler>();
builder.Services.AddScoped<IAtmozScope312ExportService, AtmozScope312ExportService>();
builder.Services.AddScoped<
    IPurchasedServicesService,
    PurchasedServicesService>();
builder.Services.AddScoped<
    ISupplierCategoryAllocationService,
    SupplierCategoryAllocationService>();
builder.Services.AddScoped<IServiceAccountMappingService, ServiceAccountMappingService>();

builder.Services.AddControllers(options =>
{
    options.ModelMetadataDetailsProviders.Add(
        new SystemTextJsonValidationMetadataProvider());

    // Swedish text when a [BindRequired] parameter is missing, e.g. no year in the query (IF-G.01).
    options.ModelBindingMessageProvider.SetMissingBindRequiredValueAccessor(
        fieldName => $"Värdet för {fieldName} saknas.");
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Gör tjänsten tillgänglig för dependency injection.
builder.Services.AddScoped<ProductMaterialQueryService>();

builder.Services.AddScoped<IVismaGoodsImportService, VismaGoodsImportService>();
builder.Services.AddScoped<IVismaServicesImportService, VismaServicesImportService>();
builder.Services.AddScoped<IMobigoImportService, MobigoImportService>();
builder.Services.AddScoped<IAutoplanImportService, AutoplanImportService>();
builder.Services.AddScoped<IImportBatchService, ImportBatchService>();
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

var dbConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");

//Cookie Authentication
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(dbConnectionString));

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "secon.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        options.Events.OnRedirectToLogin = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };

        // Ends the session right away if the user has been deleted or had their password removed since logging in.
        options.Events.OnValidatePrincipal = async ctx =>
        {
            var userIdClaim = ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var authService = ctx.HttpContext.RequestServices.GetRequiredService<IAuthService>();

            if (!Guid.TryParse(userIdClaim, out var userId) || !await authService.IsActivatedAsync(userId))
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Exit right away with a readable explanation if the database can't be reached
var dbConnectionError = await DatabaseConnectionCheck.GetConnectionErrorAsync(dbConnectionString, app.Environment.EnvironmentName);

if (dbConnectionError is not null)
{
    Console.Error.WriteLine(dbConnectionError);
    return 1;
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

return 0;

public partial class Program { }