using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;

namespace TruckFlow.Controllers;

public abstract class BaseController(ApplicationDbContext db) : Controller
{
    protected ApplicationDbContext Db { get; } = db;
    private ApplicationUser? _currentUser;

    protected async Task<ApplicationUser?> CurrentUserAsync()
    {
        if (_currentUser is not null) return _currentUser;
        var name = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(name)) return null;
        _currentUser = await Db.Users.FirstOrDefaultAsync(x => x.UserName == name);
        return _currentUser;
    }

    protected async Task<Guid?> CompanyIdAsync() => (await CurrentUserAsync())?.CompanyId;

    protected async Task<Company?> CurrentCompanyAsync()
    {
        var id = await CompanyIdAsync();
        return id is null ? null : await Db.Companies.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
    }

    protected bool IsAdmin => User.IsInRole(AppRoles.Admin);
    protected bool IsDispatcher => User.IsInRole(AppRoles.Dispatcher);

    protected IActionResult SetupRequired() => RedirectToAction("Index", "Setup");

    protected void Success(string message) => TempData["Success"] = message;
    protected void Error(string message) => TempData["Error"] = message;

    protected static int NormalizePage(int page) => page < 1 ? 1 : page;

    protected static string? CleanSearch(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
