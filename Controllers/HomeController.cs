using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace TruckFlow.Controllers;

public class HomeController(ILogger<HomeController> logger) : Controller
{
    [AllowAnonymous]
    public IActionResult Index() => User.Identity?.IsAuthenticated == true
        ? RedirectToAction("Index", "Dashboard")
        : RedirectToAction("Login", "Account");

    [AllowAnonymous]
    public IActionResult Error()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        logger.LogError(feature?.Error, "Необроблена помилка на шляху {Path}", feature?.Path);
        return View();
    }

    [AllowAnonymous]
    public new IActionResult StatusCode(int code)
    {
        ViewData["Code"] = code;
        return View("StatusCode");
    }
}
