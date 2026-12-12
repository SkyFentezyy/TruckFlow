using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;

namespace TruckFlow.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class UsersController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users) : BaseController(db)
{
    public async Task<IActionResult> Index()
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        ViewData["Title"] = "Користувачі";
        var list = await Db.Users.Where(x => x.CompanyId == companyId).OrderBy(x => x.FullName).ToListAsync();
        var roleMap = new Dictionary<string, string>();
        foreach (var user in list)
            roleMap[user.Id] = string.Join(", ", await users.GetRolesAsync(user));
        return View(new SettingsViewModel { Users = list, UserRoles = roleMap });
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewData["Title"] = "Новий користувач";
        return View(new UserRowInput());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserRowInput model)
    {
        ViewData["Title"] = "Новий користувач";
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        if (string.IsNullOrWhiteSpace(model.Password) || model.Password.Length < 6)
            ModelState.AddModelError(nameof(model.Password), "Пароль мінімум 6 символів.");
        if (model.Role is not (AppRoles.Admin or AppRoles.Dispatcher))
            ModelState.AddModelError(nameof(model.Role), "Невірна роль.");
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true,
            FullName = model.FullName.Trim(),
            CompanyId = companyId,
            IsActive = model.IsActive
        };

        var result = await users.CreateAsync(user, model.Password!);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View(model);
        }

        await users.AddToRoleAsync(user, model.Role);
        Success($"Користувача {user.FullName} створено.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var companyId = await CompanyIdAsync();
        var user = await Db.Users.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (user is null) return NotFound();
        ViewData["Title"] = "Редагування користувача";
        ViewData["UserId"] = user.Id;
        var roles = await users.GetRolesAsync(user);
        return View(new UserRowInput
        {
            Email = user.Email ?? "",
            FullName = user.FullName,
            Role = roles.FirstOrDefault() ?? AppRoles.Dispatcher,
            IsActive = user.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, UserRowInput model)
    {
        ViewData["Title"] = "Редагування користувача";
        ViewData["UserId"] = id;
        var companyId = await CompanyIdAsync();
        var user = await Db.Users.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (user is null) return NotFound();

        if (string.IsNullOrWhiteSpace(model.FullName)) ModelState.AddModelError(nameof(model.FullName), "Вкажіть ім'я.");
        if (model.Role is not (AppRoles.Admin or AppRoles.Dispatcher))
            ModelState.AddModelError(nameof(model.Role), "Невірна роль.");
        if (user.Id == (await CurrentUserAsync())?.Id && (!model.IsActive || model.Role != AppRoles.Admin))
            ModelState.AddModelError("", "Не можна вимкнути або позбавити прав власний акаунт.");
        if (!ModelState.IsValid) return View(model);

        user.FullName = model.FullName.Trim();
        user.IsActive = model.IsActive;
        var update = await users.UpdateAsync(user);
        if (!update.Succeeded)
        {
            foreach (var error in update.Errors) ModelState.AddModelError("", error.Description);
            return View(model);
        }

        var currentRoles = await users.GetRolesAsync(user);
        if (!currentRoles.Contains(model.Role))
        {
            await users.RemoveFromRolesAsync(user, currentRoles);
            await users.AddToRoleAsync(user, model.Role);
        }

        if (!string.IsNullOrWhiteSpace(model.Password))
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var reset = await users.ResetPasswordAsync(user, token, model.Password!);
            if (!reset.Succeeded)
                foreach (var error in reset.Errors) ModelState.AddModelError("", error.Description);
        }

        Success("Зміни збережено.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var companyId = await CompanyIdAsync();
        var user = await Db.Users.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (user is null) return NotFound();
        if (user.Id == (await CurrentUserAsync())?.Id)
        {
            Error("Не можна вимкнути власний акаунт.");
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = !user.IsActive;
        await users.UpdateAsync(user);
        Success(user.IsActive ? "Користувача активовано." : "Користувача вимкнено.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var companyId = await CompanyIdAsync();
        var user = await Db.Users.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (user is null) return NotFound();
        if (user.Id == (await CurrentUserAsync())?.Id)
        {
            Error("Не можна видалити власний акаунт.");
            return RedirectToAction(nameof(Index));
        }

        await users.DeleteAsync(user);
        Success("Користувача видалено.");
        return RedirectToAction(nameof(Index));
    }
}
