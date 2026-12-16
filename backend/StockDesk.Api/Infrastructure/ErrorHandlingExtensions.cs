using Microsoft.AspNetCore.Diagnostics;
using StockDesk.Api.Dtos;

namespace StockDesk.Api.Infrastructure;

/// <summary>Every non-2xx response uses the standard error shape. Internals go to logs, never to the client.</summary>
public static class ErrorHandlingExtensions
{
    public static IApplicationBuilder UseStandardErrors(this IApplicationBuilder app)
    {
        app.UseExceptionHandler(handler => handler.Run(async context =>
        {
            var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
            var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Errors");
            logger.LogError(exception, "Unhandled error. RequestId={RequestId}", context.TraceIdentifier);
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(Build(context, "internal_error", "אירעה שגיאה בשרת"));
        }));

        // Turns bodyless 4xx/5xx (unknown route, 405, ...) into the standard shape.
        app.UseStatusCodePages(async status =>
        {
            var context = status.HttpContext;
            var (code, message) = context.Response.StatusCode switch
            {
                400 => ("bad_request", "הבקשה אינה תקינה"),
                404 => ("not_found", "המשאב לא נמצא"),
                405 => ("method_not_allowed", "הפעולה אינה נתמכת"),
                _ => ("error", "הבקשה נכשלה")
            };
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(Build(context, code, message));
        });

        return app;
    }

    private static ApiErrorDto Build(HttpContext context, string code, string message) =>
        new(new ApiErrorBodyDto(code, message), context.TraceIdentifier);
}
