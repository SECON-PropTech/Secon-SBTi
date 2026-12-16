using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Importing.VismaGoods;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Controllers;

[ApiController]
[Route("api/imports/visma-goods")]
[HasPermission(Permission.ImportVismaGoods)]
public class VismaGoodsImportsController(
    IVismaGoodsImportService importService,
    ILogger<VismaGoodsImportsController>? logger = null) : ControllerBase
{
    // A little more than the largest allowed file, to leave room for the multipart form around it.
    private const long MaxRequestSize = VismaGoodsImportService.MaxFileSize + 1024 * 1024;

    [HttpPost("preview")]
    [RequestSizeLimit(MaxRequestSize)]
    [ProducesResponseType(typeof(VismaGoodsImportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<VismaGoodsImportResponse>> Preview(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return this.FieldValidationProblem("file", "Välj en fil.");
        }

        await using var content = file.OpenReadStream();
        var result = await importService.PreviewAsync(content, file.FileName, cancellationToken);

        return ToActionResult(result, StatusCodes.Status200OK);
    }

    [HttpPost]
    [RequestSizeLimit(MaxRequestSize)]
    [ProducesResponseType(typeof(VismaGoodsImportResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(VismaGoodsImportResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(VismaGoodsImportResponse), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<VismaGoodsImportResponse>> Import(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userId, out var importedBy) || importedBy == Guid.Empty)
        {
            return Unauthorized(new
            {
                message = "Din inloggning kunde inte verifieras. Logga in igen."
            });
        }

        if (file is null)
        {
            return this.FieldValidationProblem("file", "Välj en fil.");
        }

        try
        {
            await using var content = file.OpenReadStream();
            var result = await importService.ImportAsync(content, file.FileName, importedBy, cancellationToken);

            return ToActionResult(result, StatusCodes.Status201Created);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger?.LogError(
                "Visma goods import could not be completed. Error type: {ErrorType}.",
                exception.GetType().Name);

            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Importen kunde inte slutföras.",
                detail:
                    "Förhandsgranska filen igen innan du försöker importera på nytt. " +
                    "Kontakta en administratör om felet kvarstår.");
        }
    }

    private ActionResult<VismaGoodsImportResponse> ToActionResult(
        VismaGoodsImportResult result,
        int successStatusCode)
    {
        return result.Status switch
        {
            VismaGoodsImportStatus.Ok =>
                StatusCode(successStatusCode, result.Response),
            VismaGoodsImportStatus.Blocked when result.Response!.Blockers.Contains(VismaGoodsBlockers.FileAlreadyImported) =>
                Conflict(result.Response),
            VismaGoodsImportStatus.Blocked =>
                UnprocessableEntity(result.Response),
            VismaGoodsImportStatus.InvalidFile =>
                this.FieldValidationProblem("file", result.Message!),
            VismaGoodsImportStatus.InvalidUser =>
                Unauthorized(new { message = result.Message }),
            _ => throw new InvalidOperationException("Okänt resultat för import från Visma.")
        };
    }
}
