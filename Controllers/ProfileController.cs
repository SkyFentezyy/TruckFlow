using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TruckFlow.Data;
using TruckFlow.Models;

namespace TruckFlow.Controllers;

public class ChangePasswordInput
{
    [Required(ErrorMessage = "Вкажіть поточний пароль"), DataType(DataType.Password)]
    [Display(Name = "Поточний пароль")]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть новий пароль"), MinLength(6, ErrorMessage = "Мінімум 6 символів")]
    [DataType(DataType.Password), Display(Name = "Новий пароль")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Повторіть новий пароль"), DataType(DataType.Password), Compare(nameof(NewPassword), ErrorMessage = "Паролі не збігаються")]
    [Display(Name = "Новий пароль ще раз")]
    public string ConfirmPassword { get; set; } = "";
}

public class ProfileController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn) : BaseController(db)
{
    public async Task<IActionResult> Index()
    {
        var user = await CurrentUserAsync();
        if (user is null) return Challenge();
        ViewData["Title"] = "Мій профіль";
        ViewBag.Company = await CurrentCompanyAsync();
        return View(user);
    }

    [HttpGet]
    public IActionResult ChangePassword()
    {
        ViewData["Title"] = "Зміна пароля";
        return View(new ChangePasswordInput());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordInput model)
    {
        ViewData["Title"] = "Зміна пароля";
        if (!ModelState.IsValid) return View(model);

        var user = await CurrentUserAsync();
        if (user is null) return Challenge();

        var result = await users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View(model);
        }

        await signIn.RefreshSignInAsync(user);
        Success("Пароль успішно змінено.");
        return RedirectToAction(nameof(Index));
    }
}
