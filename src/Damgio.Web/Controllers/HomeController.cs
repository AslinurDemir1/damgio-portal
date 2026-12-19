using System.Diagnostics;
using Damgio.Web.Models;
using Damgio.Web.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Damgio.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    /// <summary>Unhandled exception page (outside Development). Never shows exception details.</summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return ErrorView(StatusCodes.Status500InternalServerError, originalPath: null);
    }

    /// <summary>
    /// W8: Turkish page for 404 / 400 / 405 … — reached through <c>UseStatusCodePagesWithReExecute("/hata/{0}")</c>.
    /// </summary>
    [Route("hata/{code:int}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult StatusPage(int code)
    {
        var originalPath = HttpContext.Features.Get<IStatusCodeReExecuteFeature>()?.OriginalPath;
        return ErrorView(code is >= 400 and <= 599 ? code : StatusCodes.Status404NotFound, originalPath);
    }

    private ViewResult ErrorView(int statusCode, string? originalPath)
    {
        var text = ErrorMessages.ForPage(statusCode);
        Response.StatusCode = statusCode;

        return View("Error", new ErrorViewModel
        {
            StatusCode = statusCode,
            Title = text.Title,
            Message = text.Message,
            OriginalPath = originalPath,
            RequestId = statusCode >= 500 ? Activity.Current?.Id ?? HttpContext.TraceIdentifier : null,
        });
    }
}
