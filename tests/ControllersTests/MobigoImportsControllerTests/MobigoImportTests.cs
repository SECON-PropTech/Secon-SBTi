
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Importing.Mobigo;
using SeconSbtiBackend.Validation;

namespace tests.ControllersTests.MobigoImportsControllerTests;

public class MobigoImportTests
{
    private readonly IMobigoImportService _importService;
    private readonly MobigoImportsController _controller;

    public MobigoImportTests()
    {
        _importService = Substitute.For<IMobigoImportService>();
        _controller = new MobigoImportsController(_importService);
    }

    /***********************Helpers**************************/
    private void SetUser(string? userId)
    {
        var claims = userId is null
            ? []
            : new[] { new Claim(ClaimTypes.NameIdentifier, userId) };

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(
                    new ClaimsIdentity(claims, "Test"))
            }
        };
    }

    private Guid SetValidUser()
    {
        var userId = Guid.NewGuid();
        SetUser(userId.ToString());
        return userId;
    }

    private static IFormFile CreateFile(string fileName)
    {
        var stream = new MemoryStream(Encoding.UTF8.GetBytes("test content"));
        return new FormFile(stream, 0, stream.Length, "file", fileName);
    }

    private static MobigoImportResponse CreateResponse(
        bool canImport = true,
        List<string>? blockers = null)
    {
        return new MobigoImportResponse
        {
            FileName = "materials.xlsx",
            CanImport = canImport,
            Blockers = blockers ?? [],
            Warnings = [],
            Issues = [],
            ToImport = new MobigoLinesSummary(1, 1, 10),
            AlreadyImported = new MobigoLinesSummary(0, 0, 0),
            LinesToImport = [],
            ChangedLines = [],
            NewProducts = [],
            SkippedRows = [],
            Total = 100
        };
    }

    /*******************User and permission to import**********************/
    [Fact]
    public async Task Import_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
    {
        SetUser(null);
        var result = await _controller.Import(null, CancellationToken.None);

        var unauthorized = result.Result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
        unauthorized.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);

        await _importService.DidNotReceive().ImportAsync(
            Arg.Any<Stream>(),
            Arg.Any<string>(),
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Import_WhenUserIdIsInvalid_ReturnsUnauthorized()
    {
        SetUser("not-a-guid");
        var result = await _controller.Import(
            CreateFile("materials.xlsx"), CancellationToken.None);

        result.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task Import_WhenUserIdIsEmpty_ReturnsUnauthorized()
    {
        SetUser(Guid.Empty.ToString());
        var result = await _controller.Import(
            CreateFile("materials.xlsx"),
            CancellationToken.None);

        result.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    /*********************File import***********************/
    [Fact]
    public async Task Import_WhenFileIsNull_ReturnsBadRequest()
    {
        SetValidUser();
        var result = await _controller.Import(null, CancellationToken.None);
        result.Result.Should().BeOfType<BadRequestObjectResult>();

        _controller.ModelState["file"]!.Errors.Should().ContainSingle()
            .Which.ErrorMessage.Should().Be("Välj en fil.");

        await _importService.DidNotReceive().ImportAsync(
            Arg.Any<Stream>(),
            Arg.Any<string>(),
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Import_WhenImportIsSuccessful_ReturnsCreated()
    {
        var userId = SetValidUser();
        var file = CreateFile("materials.xlsx");
        var response = CreateResponse();

        _importService.ImportAsync(
            Arg.Any<Stream>(),
            file.FileName,
            userId,
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult(MobigoImportStatus.Ok, response));

        var result = await _controller.Import(file, CancellationToken.None);
        var objectResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(StatusCodes.Status201Created);
        objectResult.Value.Should().Be(response);
    }

    [Fact]
    public async Task Import_WhenFileIsAlreadyImported_ReturnsConflict()
    {
        SetValidUser();
        var file = CreateFile("materials.xlsx");
        var response = CreateResponse(
            canImport: false,
            blockers: [MobigoBlockers.FileAlreadyImported]);

        _importService.ImportAsync(
            Arg.Any<Stream>(),
            file.FileName,
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult(MobigoImportStatus.Blocked, response));

        var result = await _controller.Import(file, CancellationToken.None);
        var conflict = result.Result.Should().BeOfType<ConflictObjectResult>().Subject;
        conflict.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        conflict.Value.Should().Be(response);
    }

    [Fact]
    public async Task Import_WhenImportIsBlocked_ReturnsUnprocessableEntity()
    {
        SetValidUser();
        var file = CreateFile("materials.xlsx");
        var response = CreateResponse(
            canImport: false,
            blockers: [MobigoBlockers.InvalidRows]);

        _importService.ImportAsync(
            Arg.Any<Stream>(),
            file.FileName,
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult(MobigoImportStatus.Blocked, response));

        var result = await _controller.Import(file, CancellationToken.None);
        var unprocessable = result.Result.Should().BeOfType<UnprocessableEntityObjectResult>().Subject;
        unprocessable.StatusCode.Should().Be(StatusCodes.Status422UnprocessableEntity);
        unprocessable.Value.Should().Be(response);
    }

    [Fact]
    public async Task Import_WhenFileIsInvalid_ReturnsBadRequest()
    {
        SetValidUser();
        var file = CreateFile("materials.xlsx");
        const string message = "Filen är tom.";
        _importService.ImportAsync(
            Arg.Any<Stream>(),
            file.FileName,
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult(MobigoImportStatus.InvalidFile, Message: message));

        var result = await _controller.Import(file, CancellationToken.None);
        var badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        _controller.ModelState["file"]!.Errors.Should().ContainSingle()
            .Which.ErrorMessage.Should().Be(message);
    }

    [Fact]
    public async Task Import_WhenServiceReturnsInvalidUser_ReturnsUnauthorized()
    {
        SetValidUser();
        var file = CreateFile("materials.xlsx");
        const string message = "Användarkontot finns inte längre.";

        _importService.ImportAsync(
            Arg.Any<Stream>(),
            file.FileName,
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult(MobigoImportStatus.InvalidUser, Message: message));

        var result = await _controller.Import(file, CancellationToken.None);
        var unauthorized = result.Result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
        unauthorized.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        unauthorized.Value.Should().BeEquivalentTo(new { message });
    }

    [Fact]
    public async Task Import_PassesCorrectUserIdToService()
    {
        var userId = SetValidUser();
        var file = CreateFile("materials.xlsx");

        _importService.ImportAsync(
            Arg.Any<Stream>(),
            Arg.Any<string>(),
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult(MobigoImportStatus.Ok, CreateResponse()));

        await _controller.Import(file, CancellationToken.None);

        await _importService.Received(1).ImportAsync(
            Arg.Any<Stream>(),
            "materials.xlsx",
            userId,
            CancellationToken.None);
    }

    [Fact]
    public async Task Import_PassesCancellationTokenToService()
    {
        var userId = SetValidUser();
        var file = CreateFile("materials.xlsx");
        using var cts = new CancellationTokenSource();
        var cancellationToken = cts.Token;

        _importService.ImportAsync(
            Arg.Any<Stream>(),
            Arg.Any<string>(),
            userId,
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult(MobigoImportStatus.Ok, CreateResponse()));

        await _controller.Import(file, cancellationToken);

        await _importService.Received(1).ImportAsync(
            Arg.Any<Stream>(),
            "materials.xlsx",
            userId,
            cancellationToken);
    }

    [Fact]
    public async Task Import_WhenResultIsUnknown_ThrowsInvalidOperationException()
    {
        SetValidUser();
        var file = CreateFile("materials.xlsx");

        _importService.ImportAsync(
            Arg.Any<Stream>(),
            file.FileName,
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult((MobigoImportStatus)999));

        var result = await _controller.Import(file, CancellationToken.None);
        var problem = result.Result.Should().BeOfType<ObjectResult>().Subject;
        problem.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
    }

}
