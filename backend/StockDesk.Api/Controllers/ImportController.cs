using Microsoft.AspNetCore.Mvc;
using StockDesk.Api.Dtos;
using StockDesk.Api.Parsers;
using StockDesk.Api.Services;

namespace StockDesk.Api.Controllers;

[ApiController]
[Route("api/import")]
public class ImportController(IImportService import) : ControllerBase
{
    public const long MaxFileBytes = 5 * 1024 * 1024;

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileBytes + 64 * 1024)]
    public async Task<IActionResult> Post(IFormFile? file, [FromForm] string? format, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return Fail(StatusCodes.Status400BadRequest, "bad_request", "לא נבחר קובץ");
        if (file.Length > MaxFileBytes)
            return Fail(StatusCodes.Status413PayloadTooLarge, "payload_too_large", "הקובץ גדול מדי (מקסימום 5MB)");

        ImportFormat? requested = null;
        if (!string.IsNullOrWhiteSpace(format))
        {
            if (!Enum.TryParse<ImportFormat>(format, true, out var parsed) || !Enum.IsDefined(parsed))
                return Fail(StatusCodes.Status400BadRequest, "bad_request", "פורמט ייבוא לא מוכר");
            requested = parsed;
        }

        await using var stream = file.OpenReadStream();
        var result = await import.ImportAsync(file.FileName, stream, requested, ct);

        if (result.Errors.Count > 0)
        {
            return Fail(
                StatusCodes.Status422UnprocessableEntity,
                "validation_failed",
                "הקובץ לא יובא: נמצאו שגיאות. לא בוצע שינוי בנתונים",
                new { errors = result.Errors });
        }
        return Ok(result);
    }

    private ObjectResult Fail(int status, string code, string message, object? details = null) =>
        StatusCode(status, new ApiErrorDto(new ApiErrorBodyDto(code, message, details), HttpContext.TraceIdentifier));
}
