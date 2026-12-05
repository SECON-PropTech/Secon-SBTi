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

public class MobigoPreviewTests
{
    private readonly IMobigoImportService _importService;
    private readonly MobigoImportsController _controller;

    public MobigoPreviewTests()
    {
        _importService = Substitute.For<IMobigoImportService>();
        _controller = new MobigoImportsController(_importService);
    }

    [Fact]
    public async Task Preview_WhenFileIsProvided_PassesFileStreamToImportService()
    {
        var file = CreateFile("materials.xlsx");
        Stream? receivedStream = null;
        _importService.PreviewAsync(
                Arg.Any<Stream>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                receivedStream = callInfo.Arg<Stream>();

                return new MobigoImportResult(MobigoImportStatus.Ok, CreateResponse());
            });

        await _controller.Preview(file, CancellationToken.None);
        receivedStream.Should().NotBeNull();
        receivedStream.Should().BeAssignableTo<Stream>();
        receivedStream!.CanRead.Should().BeTrue();
    }

    [Fact]
    public async Task Preview_WhenFileIsProvided_PassesCorrectFileContent()
    {
        var expectedContent = Encoding.UTF8.GetBytes("test content");
        var file = CreateFile("materials.xlsx", expectedContent);
        byte[]? actualContent = null;

        _importService.PreviewAsync(
                Arg.Any<Stream>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(async callInfo =>
            {
                var stream = callInfo.Arg<Stream>();
                using var memoryStream = new MemoryStream();
                await stream.CopyToAsync(memoryStream);
                actualContent = memoryStream.ToArray();

                return new MobigoImportResult(MobigoImportStatus.Ok, CreateResponse());
            });

        await _controller.Preview(file, CancellationToken.None);
        actualContent.Should().BeEquivalentTo(expectedContent);
    }

    [Fact]
    public async Task Preview_WhenFileIsProvided_CallsImportServiceExactlyOnce()
    {
        var file = CreateFile("materials.xlsx");

        _importService.PreviewAsync(
                Arg.Any<Stream>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(new MobigoImportResult(MobigoImportStatus.Ok, CreateResponse()));

        await _controller.Preview(file, CancellationToken.None);
        await _importService.Received(1).PreviewAsync(
            Arg.Any<Stream>(),
            "materials.xlsx",
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Preview_WhenFileIsNull_ReturnsBadRequest()
    {
        var result = await _controller.Preview(null, CancellationToken.None);
        var badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        _controller.ModelState.IsValid.Should().BeFalse();
        _controller.ModelState["file"]!.Errors.Should().ContainSingle()
            .Which.ErrorMessage.Should().Be("Välj en fil.");

        await _importService.DidNotReceive().PreviewAsync(
            Arg.Any<Stream>(),
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Preview_WhenImportIsSuccessful_ReturnsOk()
    {
        var file = CreateFile("materials.xlsx");
        var response = CreateResponse();

        _importService.PreviewAsync(
            Arg.Any<Stream>(),
            file.FileName,
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult(MobigoImportStatus.Ok, response));

        var result = await _controller.Preview(file, CancellationToken.None);
        var objectResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(StatusCodes.Status200OK);
        objectResult.Value.Should().Be(response);
    }

    [Fact]
    public async Task Preview_WhenFileIsAlreadyImported_ReturnsConflict()
    {
        var file = CreateFile("materials.xlsx");
        var response = CreateResponse(
            canImport: false,
            blockers: [MobigoBlockers.FileAlreadyImported]);

        _importService.PreviewAsync(
            Arg.Any<Stream>(),
            file.FileName,
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult(MobigoImportStatus.Blocked, response));

        var result = await _controller.Preview(file, CancellationToken.None);
        var conflict = result.Result.Should().BeOfType<ConflictObjectResult>().Subject;
        conflict.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        conflict.Value.Should().Be(response);
    }

    [Fact]
    public async Task Preview_WhenImportIsBlocked_ReturnsUnprocessableEntity()
    {
        var file = CreateFile("materials.xlsx");
        var response = CreateResponse(canImport: false, blockers: [MobigoBlockers.InvalidRows]);

        _importService.PreviewAsync(
            Arg.Any<Stream>(),
            file.FileName,
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult(MobigoImportStatus.Blocked, response));

        var result = await _controller.Preview(file, CancellationToken.None);
        var unprocessable = result.Result.Should().BeOfType<UnprocessableEntityObjectResult>().Subject;
        unprocessable.StatusCode.Should().Be(StatusCodes.Status422UnprocessableEntity);
        unprocessable.Value.Should().Be(response);
    }

    [Fact]
    public async Task Preview_WhenFileIsInvalid_ReturnsBadRequest()
    {
        var file = CreateFile("materials.xlsx");
        const string message = "Filen är tom.";

        _importService.PreviewAsync(
            Arg.Any<Stream>(),
            file.FileName,
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult(MobigoImportStatus.InvalidFile, Message: message));

        var result = await _controller.Preview(file, CancellationToken.None);
        var badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        _controller.ModelState["file"]!.Errors.Should().ContainSingle()
            .Which.ErrorMessage.Should().Be(message);
    }

    [Fact]
    public async Task Preview_WhenServiceReturnsInvalidUser_ReturnsUnauthorized()
    {
        var file = CreateFile("materials.xlsx");
        const string message = "Användaren är ogiltig.";

        _importService.PreviewAsync(
            Arg.Any<Stream>(),
            file.FileName,
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult(MobigoImportStatus.InvalidUser, Message: message));

        var result = await _controller.Preview(file, CancellationToken.None);
        var unauthorized = result.Result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
        unauthorized.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        unauthorized.Value.Should().BeEquivalentTo(new { message });
    }

    [Fact]
    public async Task Preview_PassesFileNameAndCancellationToken()
    {
        var file = CreateFile("materials.xlsx");
        using var cts = new CancellationTokenSource();
        var cancellationToken = cts.Token;

        _importService.PreviewAsync(
            Arg.Any<Stream>(),
            Arg.Any<string>(),
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult(MobigoImportStatus.Ok, CreateResponse()));

        await _controller.Preview(file, cancellationToken);

        await _importService.Received(1).PreviewAsync(
            Arg.Any<Stream>(),
            "materials.xlsx",
            cancellationToken);
    }

    [Fact]
    public async Task Preview_WhenResultIsUnknown_ThrowsInvalidOperationException()
    {
        var file = CreateFile("materials.xlsx");
        _importService.PreviewAsync(
            Arg.Any<Stream>(),
            file.FileName,
            Arg.Any<CancellationToken>())
        .Returns(new MobigoImportResult((MobigoImportStatus)999));

        var act = () => _controller.Preview(file, CancellationToken.None);
        await act.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("Okänt resultat för import från Mobigo.");
    }

    private static IFormFile CreateFile(string fileName, byte[]? content = null)
    {
        content ??= Encoding.UTF8.GetBytes("test content");
        var stream = new MemoryStream(content);

        return new FormFile(
            stream,
            0,
            stream.Length,
            "file",
            fileName);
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
}