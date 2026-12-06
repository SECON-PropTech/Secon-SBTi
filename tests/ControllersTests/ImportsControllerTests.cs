using FluentAssertions;
using NSubstitute;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Importing.ImportBatches;
using Microsoft.AspNetCore.Mvc;

namespace tests.ControllersTests;

public class ImportsControllerTests
{
    private readonly IImportBatchService _importBatchService;
    private readonly ImportsController _controller;

    public ImportsControllerTests()
    {
        _importBatchService = Substitute.For<IImportBatchService>();
        _controller = new ImportsController(_importBatchService);
    }

    /*************************GET************************/
    [Fact]
    public async Task GetAll_ReturnsAllImports()
    {
        var imports = new List<ImportBatchResponse>
        {
            new(
                Guid.NewGuid(),
                "visma_4010",
                DateTime.UtcNow,
                "test@example.com",
                ["invoice.xlsx"],
                10,
                true),

            new(
                Guid.NewGuid(),
                "mobigo",
                DateTime.UtcNow,
                "test@example.com",
                ["materials.xlsx"],
                20,
                true)
        };

        _importBatchService.GetAllAsync(Arg.Any<CancellationToken>()).Returns(imports);

        var result = await _controller.GetAll(CancellationToken.None);
        result.Should().BeEquivalentTo(imports);
        await _importBatchService.Received(1).GetAllAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAll_WhenNoImportsExist_ReturnsEmptyList()
    {
        _importBatchService.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns(new List<ImportBatchResponse>());

        var result = await _controller.GetAll(CancellationToken.None);
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAll_PassesCancellationTokenToService()
    {
        using var cts = new CancellationTokenSource();
        var cancellationToken = cts.Token;

        _importBatchService .GetAllAsync(Arg.Any<CancellationToken>())
            .Returns(new List<ImportBatchResponse>());

        await _controller.GetAll(cancellationToken);
        await _importBatchService.Received(1).GetAllAsync(cancellationToken);
    }

    /*****************************DELETE****************************/
    [Fact]
    public async Task Delete_WhenImportIsDeleted_ReturnsNoContent()
    {
        var id = Guid.NewGuid();

        _importBatchService.DeleteAsync(id, Arg.Any<CancellationToken>())
            .Returns(ImportBatchDeleteResult.Deleted);

        var result = await _controller.Delete(id, CancellationToken.None);
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task Delete_WhenImportDoesNotExist_ReturnsNotFound()
    {
        var id = Guid.NewGuid();
        _importBatchService.DeleteAsync(id, Arg.Any<CancellationToken>())
            .Returns(ImportBatchDeleteResult.NotFound);

        var result = await _controller.Delete(id, CancellationToken.None);
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Delete_WhenLaterMobigoImportExists_ReturnsConflict()
    {
        var id = Guid.NewGuid();
        _importBatchService.DeleteAsync(id, Arg.Any<CancellationToken>())
            .Returns(ImportBatchDeleteResult.LaterImportExists);

        var result = await _controller.Delete(id, CancellationToken.None);
        var conflict = result.Should().BeOfType<ConflictObjectResult>().Subject;

        conflict.Value.Should().BeEquivalentTo(new
        {
            message = "Det finns en senare import från Mobigo. Ångra den först."
        });
    }

    [Fact]
    public async Task Delete_WhenResultIsUnknown_ThrowsInvalidOperationException()
    {
        var id = Guid.NewGuid();
        _importBatchService.DeleteAsync(id, Arg.Any<CancellationToken>())
            .Returns((ImportBatchDeleteResult)999);

        var act = () => _controller.Delete(id, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Okänt resultat när en import ångras.");
    }

    [Fact]
    public async Task Delete_PassesCancellationTokenToService()
    {
        var id = Guid.NewGuid();
        using var cts = new CancellationTokenSource();
        var cancellationToken = cts.Token;

        _importBatchService.DeleteAsync(id, Arg.Any<CancellationToken>())
            .Returns(ImportBatchDeleteResult.Deleted);

        await _controller.Delete(id, cancellationToken);
        await _importBatchService.Received(1).DeleteAsync(id, cancellationToken);
    }
}