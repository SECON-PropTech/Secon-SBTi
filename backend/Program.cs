using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;

using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.AspNetCore.RateLimiting;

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
builder.Services.AddSingleton<LoginAccountLimiter>();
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
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = false;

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
            var sessionIdClaim = ctx.Principal?.FindFirstValue("session_id");
            var versionClaim = ctx.Principal?.FindFirstValue("session_version");
            var authService = ctx.HttpContext.RequestServices.GetRequiredService<IAuthService>();

            if (!Guid.TryParse(userIdClaim, out var userId)
                || !Guid.TryParse(sessionIdClaim, out var sessionId)
                || !int.TryParse(versionClaim, out var version)
                || !await authService.IsSessionValidAsync(userId, sessionId, version))
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context =>
    {
        // Configurable so tests can raise the limit.
        var limit = context.RequestServices.GetRequiredService<IConfiguration>()
            .GetValue("RateLimiting:LoginPermitLimit", 10);

        return RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit,
                Window = TimeSpan.FromMinutes(1)
            });
    });
});

var app = builder.Build();

// Exit right away with a readable explanation if the database can't be reached
var dbConnectionError = await DatabaseConnectionCheck.GetConnectionErrorAsync(dbConnectionString, app.Environment.EnvironmentName);

if (dbConnectionError is not null)
{
    Console.Error.WriteLine(dbConnectionError);
    return 1;
}

var isTestable = app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Test");
if (isTestable)
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}
else
{
    app.UseHsts();
}

app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    await next();
});

app.UseHttpsRedirection();

// Blocks state-changing requests that the browser says come from another origin (CSRF).
app.Use(async (context, next) =>
{
    var method = context.Request.Method;
    var site = context.Request.Headers["Sec-Fetch-Site"].ToString();

    if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && !HttpMethods.IsOptions(method)
        && site is "cross-site" or "same-site")
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    await next();
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

app.Run();

return 0;

public partial class Program { }