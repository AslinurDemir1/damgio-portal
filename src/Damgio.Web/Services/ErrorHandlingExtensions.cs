using System.Diagnostics;
using Damgio.Web.Auth;
using Microsoft.AspNetCore.Diagnostics;

namespace Damgio.Web.Services;

/// <summary>
/// W8 error pipeline.
/// <list type="bullet">
/// <item><c>/api/...</c>: unhandled exceptions and empty error responses (unknown route, wrong method …)
/// always return an <c>ApiErrorResponse</c> JSON body — never an HTML page.</item>
/// <item>MVC pages: 404 / 400 / 405 … re-execute <c>/hata/{code}</c> (Turkish page);
/// outside Development unhandled exceptions show <c>/Home/Error</c>.</item>
/// </list>
/// </summary>
public static class ErrorHandlingExtensions
{
    /// <summary>Path of the HTML status page (<c>HomeController.StatusPage</c>).</summary>
    public const string StatusPagePath = "/hata/{0}";

    public static WebApplication UseDamgioErrorHandling(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            // Outer handler for MVC pages. API requests are caught by the inner handler below first.
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }

        app.UseWhen(context => ApiAuthenticationExtensions.IsApiRequest(context.Request), api =>
        {
            api.UseExceptionHandler(new ExceptionHandlerOptions { ExceptionHandler = WriteApiExceptionAsync });
            api.UseStatusCodePages(WriteApiStatusAsync);
        });

        app.UseWhen(context => !ApiAuthenticationExtensions.IsApiRequest(context.Request), web =>
        {
            web.UseStatusCodePagesWithReExecute(StatusPagePath);
        });

        return app;
    }

    private static async Task WriteApiExceptionAsync(HttpContext context)
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        if (exception is not null)
        {
            var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Damgio.Api.Errors");
            logger.LogError(exception, "API isteğinde beklenmeyen hata. {Method} {Path} TraceId={TraceId}",
                context.Request.Method, context.Request.Path, traceId);
        }

        var (statusCode, body) = ErrorMessages.ForApiException(exception ?? new Exception(), traceId);
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(body);
    }

    private static async Task WriteApiStatusAsync(StatusCodeContext statusContext)
    {
        var response = statusContext.HttpContext.Response;
        await response.WriteAsJsonAsync(ErrorMessages.ForApiStatus(response.StatusCode));
    }
}
