using Microsoft.AspNetCore.Mvc;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Importing.Autoplan;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Controllers;

/// <summary>
/// Preview of Autoplan driver statements for vehicle fuel registrations.
/// </summary>
[ApiController]
[Route("api/imports/autoplan")]
[HasPermission(Permission.WriteVehicles)]
public sealed class AutoplanImportsController(
    IAutoplanImportService importService) : ControllerBase
{
    // Leave room for the multipart form around the uploaded file.
    private const long MaxRequestSize =
        AutoplanImportService.MaxFileSize + 1024 * 1024;

    /// <summary>
    /// Reads one PDF and returns statements, fuelings and reconciliation results.
    /// The preview does not save database records.
    /// </summary>
    [HttpPost("preview")]
    [RequestSizeLimit(MaxRequestSize)]
    [ProducesResponseType(
        typeof(AutoplanImportResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AutoplanImportResponse>> Preview(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return this.FieldValidationProblem(
                "file",
                "Välj en fil.");
        }

        await using var content = file.OpenReadStream();

        var result = await importService.PreviewAsync(
            content,
            file.FileName,
            cancellationToken);

        return result.Status switch
        {
            AutoplanImportStatus.Ok =>
                Ok(result.Response),

            AutoplanImportStatus.InvalidFile =>
                this.FieldValidationProblem(
                    "file",
                    result.Message!),

            _ => throw new InvalidOperationException(
                "Okänt resultat för förhandsgranskning från Autoplan.")
        };
    }
}