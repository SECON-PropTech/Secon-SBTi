using System.Net;
using System.Net.Http.Headers;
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Importing.Autoplan;
using SeconSbtiBackend.Interfaces;
using tests.ImportingTests.Autoplan;
using Xunit;

namespace tests.ControllersTests;

/// <summary>
/// Exercises routing, permissions, multipart binding, parsing and JSON responses.
/// Uses the existing test login and the real Autoplan import service.
/// </summary>
public class AutoplanPreviewHttpTests
{
    private const string Endpoint = "/api/imports/autoplan/preview";

    private static readonly Guid UserId = Guid.NewGuid();

    [Theory]
    [InlineData(
        false,
        Permission.WriteVehicles,
        HttpStatusCode.Unauthorized)]
    [InlineData(
        true,
        null,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.ReadVehicles,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.WriteSoldProductEndOfLife,
        HttpStatusCode.Forbidden)]
    [InlineData(
        true,
        Permission.WriteVehicles,
        HttpStatusCode.OK)]
    public async Task Preview_requires_login_and_WriteVehicles(
        bool loggedIn,
        Permission? permission,
        HttpStatusCode expectedStatus)
    {
        await using var app = await StartApi(permission);
        using var client = CreateClient(app, loggedIn);
        using var form = CreateUpload(
            AutoplanPdfBuilder.Standard().ToBytes());

        using var response = await client.PostAsync(Endpoint, form);

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task Preview_returns_parsed_data_and_summary_as_json()
    {
        await using var app = await StartApi();
        using var client = CreateClient(app);

        var pdf = new AutoplanPdfBuilder()
            .Page(
                invoiceNumber: "5133402",
                registrationNumber: "WBW02Z",
                model: "Renault Master",
                periodFrom: "26-02-01",
                periodTo: "26-02-28")
            .Line(
                date: "260110",
                fuelCode: "DIESEL",
                liters: "71,42",
                station: "OK-Q8 AB HÖRBY TANKA")
            .Line(
                date: "260126",
                fuelCode: "DIESEL",
                liters: "74,30",
                station: "OK-Q8 AB ARLÖV AUT")
            .Total("145,72")
            .ToBytes();

        using var form = CreateUpload(pdf, "statement.pdf");
        using var response = await client.PostAsync(Endpoint, form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            "statement.pdf",
            body.GetProperty("fileName").GetString());

        Assert.Equal(
            "autoplan",
            body.GetProperty("source").GetString());

        Assert.Equal(
            "2026-02-01",
            body.GetProperty("periodFrom").GetString());

        Assert.Equal(
            "2026-02-28",
            body.GetProperty("periodTo").GetString());

        Assert.Equal(
            "2026-01-10",
            body.GetProperty("fuelingDateFrom").GetString());

        Assert.Equal(
            "2026-01-26",
            body.GetProperty("fuelingDateTo").GetString());

        Assert.Equal(1, body.GetProperty("statementCount").GetInt32());
        Assert.Equal(1, body.GetProperty("vehicleCount").GetInt32());
        Assert.Equal(2, body.GetProperty("fuelingCount").GetInt32());

        Assert.Equal(
            145.72m,
            body.GetProperty("totalLiters").GetDecimal());

        Assert.Equal(
            145.72m,
            body.GetProperty("statementTotalLiters").GetDecimal());

        Assert.True(body.GetProperty("isReconciled").GetBoolean());
        Assert.Empty(body.GetProperty("issues").EnumerateArray());

        var statement = Assert.Single(
            body.GetProperty("statements").EnumerateArray());

        Assert.Equal(1, statement.GetProperty("pageNumber").GetInt32());

        Assert.Equal(
            "5133402",
            statement.GetProperty("invoiceNumber").GetString());

        Assert.Equal(
            "WBW02Z",
            statement.GetProperty("registrationNumber").GetString());

        Assert.Equal(
            "Renault Master",
            statement.GetProperty("model").GetString());

        Assert.Collection(
            statement.GetProperty("fuelings").EnumerateArray(),
            first =>
            {
                Assert.Equal(
                    "2026-01-10",
                    first.GetProperty("date").GetString());

                Assert.Equal(
                    "OK-Q8 AB HÖRBY TANKA",
                    first.GetProperty("station").GetString());

                Assert.Equal(
                    "DIESEL",
                    first.GetProperty("fuelCode").GetString());

                Assert.Equal(
                    71.42m,
                    first.GetProperty("liters").GetDecimal());
            },
            second =>
            {
                Assert.Equal(
                    "2026-01-26",
                    second.GetProperty("date").GetString());

                Assert.Equal(
                    "OK-Q8 AB ARLÖV AUT",
                    second.GetProperty("station").GetString());

                Assert.Equal(
                    "DIESEL",
                    second.GetProperty("fuelCode").GetString());

                Assert.Equal(
                    74.30m,
                    second.GetProperty("liters").GetDecimal());
            });
    }

    [Fact]
    public async Task Preview_without_file_returns_400_with_file_error()
    {
        await using var app = await StartApi();
        using var client = CreateClient(app);
        using var form = new MultipartFormDataContent();

        // A valid multipart form with a text field, but no uploaded file.
        form.Add(new StringContent("Autoplan preview test"), "description");

        using var response = await client.PostAsync(Endpoint, form);

        await AssertFileErrorAsync(response, "Välj en fil.");
    }

    [Fact]
    public async Task Preview_with_empty_file_returns_400_with_file_error()
    {
        await using var app = await StartApi();
        using var client = CreateClient(app);
        using var form = CreateUpload(Array.Empty<byte>());

        using var response = await client.PostAsync(Endpoint, form);

        await AssertFileErrorAsync(response, "Filen är tom.");
    }

    [Fact]
    public async Task Preview_with_unsupported_extension_returns_400()
    {
        await using var app = await StartApi();
        using var client = CreateClient(app);
        using var form = CreateUpload(
            AutoplanPdfBuilder.Standard().ToBytes(),
            "statement.txt");

        using var response = await client.PostAsync(Endpoint, form);

        await AssertFileErrorAsync(
            response,
            "Endast PDF-filer stöds.");
    }

    [Fact]
    public async Task Preview_with_non_pdf_content_returns_400()
    {
        await using var app = await StartApi();
        using var client = CreateClient(app);
        using var form = CreateUpload(
            Encoding.ASCII.GetBytes("This is not a PDF."));

        using var response = await client.PostAsync(Endpoint, form);

        await AssertFileErrorAsync(
            response,
            "Filen kunde inte läsas som en PDF.");
    }

    [Fact]
    public async Task Preview_with_mismatched_total_returns_200_with_issue()
    {
        await using var app = await StartApi();
        using var client = CreateClient(app);

        var pdf = new AutoplanPdfBuilder()
            .Page()
            .Line(liters: "45,12")
            .Total("50,00")
            .ToBytes();

        using var form = CreateUpload(pdf);
        using var response = await client.PostAsync(Endpoint, form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(body.GetProperty("isReconciled").GetBoolean());

        Assert.Equal(
            45.12m,
            body.GetProperty("totalLiters").GetDecimal());

        Assert.Equal(
            50m,
            body.GetProperty("statementTotalLiters").GetDecimal());

        var issue = Assert.Single(
            body.GetProperty("issues").EnumerateArray());

        Assert.Equal(1, issue.GetProperty("pageNumber").GetInt32());

        Assert.Equal(
            AutoplanPreviewIssueCodes.TotalMismatch,
            issue.GetProperty("code").GetString());

        Assert.False(string.IsNullOrWhiteSpace(
            issue.GetProperty("message").GetString()));
    }

    private static async Task AssertFileErrorAsync(
        HttpResponseMessage response,
        string expectedMessage)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problem);
        Assert.Equal(
            "En eller flera uppgifter behöver rättas.",
            problem.Title);

        Assert.Contains("file", problem.Errors.Keys);
        Assert.Equal(
            new[] { expectedMessage },
            problem.Errors["file"]);
    }

    private static MultipartFormDataContent CreateUpload(
        byte[] bytes,
        string fileName = "autoplan.pdf")
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);

        file.Headers.ContentType =
            new MediaTypeHeaderValue("application/pdf");

        form.Add(file, "file", fileName);

        return form;
    }

    private static HttpClient CreateClient(
        WebApplication app,
        bool loggedIn = true)
    {
        var client = app.GetTestClient();

        if (loggedIn)
        {
            client.DefaultRequestHeaders.Add(
                HeaderAuthenticationHandler.UserHeader,
                UserId.ToString());
        }

        return client;
    }

    private static async Task<WebApplication> StartApi(
        Permission? permission = Permission.WriteVehicles)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        // Authentication and authorization run through the HTTP pipeline.
        // Only the permission lookup is substituted; no database is needed.
        var permissions = Substitute.For<IPermissionService>();

        if (permission.HasValue)
        {
            permissions
                .HasPermissionAsync(UserId, permission.Value)
                .Returns(true);
        }

        builder.Services.AddSingleton<IPermissionService>(permissions);
        builder.Services.AddScoped<
            IAuthorizationHandler,
            PermissionHandler>();

        builder.Services.AddScoped<
            IAutoplanImportService,
            AutoplanImportService>();

        builder.Services
            .AddControllers(options =>
                options.ModelMetadataDetailsProviders.Add(
                    new SystemTextJsonValidationMetadataProvider()))
            .AddApplicationPart(
                typeof(AutoplanImportsController).Assembly);

        builder.Services
            .AddAuthentication(HeaderAuthenticationHandler.SchemeName)
            .AddScheme<
                AuthenticationSchemeOptions,
                HeaderAuthenticationHandler>(
                HeaderAuthenticationHandler.SchemeName,
                null);

        builder.Services.AddAuthorization();

        var app = builder.Build();

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        await app.StartAsync();

        return app;
    }
}