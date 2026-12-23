using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Importing.VismaServices;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Controllers;

[ApiController]
[Route("api/imports/visma-services")]
[HasPermission(Permission.ImportVismaServices)]
public class VismaServicesImportsController(
    IVismaServicesImportService importService,
    ILogger<VismaServicesImportsController>? logger = null) : ControllerBase
{
    // A little more than the largest allowed file, to leave room for the multipart form around it.
    private const long MaxRequestSize = VismaServicesImportService.MaxFileSize + 1024 * 1024;

    [HttpPost("preview")]
    [RequestSizeLimit(MaxRequestSize)]
    [ProducesResponseType(typeof(VismaServicesImportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<VismaServicesImportResponse>> Preview(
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
    [ProducesResponseType(typeof(VismaServicesImportResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(VismaServicesImportResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(VismaServicesImportResponse), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<VismaServicesImportResponse>> Import(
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
                "Visma services import could not be completed. Error type: {ErrorType}.",
                exception.GetType().Name);

            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Importen kunde inte slutföras.",
                detail:
                    "Förhandsgranska filen igen innan du försöker importera på nytt. " +
                    "Kontakta en administratör om felet kvarstår.");
        }
    }

    private ActionResult<VismaServicesImportResponse> ToActionResult(
        VismaServicesImportResult result,
        int successStatusCode)
    {
        return result.Status switch
        {
            VismaServicesImportStatus.Ok =>
                StatusCode(successStatusCode, result.Response),
            VismaServicesImportStatus.Blocked when result.Response!.Blockers.Contains(VismaServicesBlockers.FileAlreadyImported) =>
                Conflict(result.Response),
            VismaServicesImportStatus.Blocked =>
                UnprocessableEntity(result.Response),
            VismaServicesImportStatus.InvalidFile =>
                this.FieldValidationProblem("file", result.Message!),
            VismaServicesImportStatus.InvalidUser =>
                Unauthorized(new { message = result.Message }),
            _ => throw new InvalidOperationException("Okänt resultat för import från Visma.")
        };
    }
}
