using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;

namespace TruckFlow.Controllers;

public class LoginInput
{
    [Required(ErrorMessage = "Вкажіть email"), EmailAddress(ErrorMessage = "Некоректний email")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть пароль"), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Запам'ятати мене")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class AccountController(ApplicationDbContext db, SignInManager<ApplicationUser> signIn, UserManager<ApplicationUser> users)
    : BaseController(db)
{
    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Dashboard");
        if (!await Db.Users.AnyAsync()) return RedirectToAction("Index", "Setup");
        ViewData["Title"] = "Вхід";
        return View(new LoginInput { ReturnUrl = returnUrl });
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginInput model)
    {
        ViewData["Title"] = "Вхід";
        if (!ModelState.IsValid) return View(model);

        var user = await users.FindByEmailAsync(model.Email.Trim());
        if (user is null || !user.IsActive)
        {
            ModelState.AddModelError("", "Невірний email або пароль.");
            return View(model);
        }

        var result = await signIn.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            var target = !string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)
                ? model.ReturnUrl
                : Url.Action("Index", "Dashboard")!;
            return Redirect(target);
        }

        ModelState.AddModelError("", result.IsLockedOut
            ? "Забагато спроб входу. Спробуйте через 10 хвилин."
            : "Невірний email або пароль.");
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        ViewData["Title"] = "Доступ заборонено";
        return View();
    }
}
