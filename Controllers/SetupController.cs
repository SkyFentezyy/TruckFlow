using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;
using TruckFlow.Services;

namespace TruckFlow.Controllers;

public class SetupInput
{
    [Required(ErrorMessage = "Вкажіть назву компанії"), MaxLength(180)]
    [Display(Name = "Назва компанії")]
    public string CompanyName { get; set; } = "";

    [MaxLength(40), Display(Name = "Телефон")] public string Phone { get; set; } = "";
    [MaxLength(160), OptionalEmailAddress, Display(Name = "Email компанії")] public string CompanyEmail { get; set; } = "";
    [MaxLength(220), Display(Name = "Адреса")] public string Address { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть ім'я адміністратора")]
    [Display(Name = "Ім'я та прізвище")]
    public string AdminName { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть email"), EmailAddress(ErrorMessage = "Некоректний email")]
    [Display(Name = "Email для входу")]
    public string AdminEmail { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть пароль"), MinLength(8, ErrorMessage = "Мінімум 8 символів")]
    [DataType(DataType.Password), Display(Name = "Пароль")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Повторіть пароль"), DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Паролі не збігаються")]
    [Display(Name = "Пароль ще раз")]
    public string ConfirmPassword { get; set; } = "";
}

public class SetupController(ApplicationDbContext db, UserManager<ApplicationUser> users) : BaseController(db)
{
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        if (await Db.Users.AnyAsync()) return RedirectToAction("Login", "Account");
        ViewData["Title"] = "Перше налаштування";
        return View(new SetupInput());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SetupInput model)
    {
        if (await Db.Users.AnyAsync()) return RedirectToAction("Login", "Account");
        if (!ModelState.IsValid) return View(model);

        var company = new Company
        {
            Name = model.CompanyName.Trim(),
            Phone = model.Phone.Trim(),
            Email = model.CompanyEmail.Trim(),
            Address = model.Address.Trim(),
            IsConfigured = true
        };

        Db.Companies.Add(company);
        await Db.SaveChangesAsync();

        var admin = new ApplicationUser
        {
            UserName = model.AdminEmail.Trim(),
            Email = model.AdminEmail.Trim(),
            EmailConfirmed = true,
            FullName = model.AdminName.Trim(),
            CompanyId = company.Id
        };

        var result = await users.CreateAsync(admin, model.Password);
        if (!result.Succeeded)
        {
            Db.Companies.Remove(company);
            await Db.SaveChangesAsync();
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View(model);
        }

        await users.AddToRoleAsync(admin, AppRoles.Admin);
        TempData["LoginEmail"] = admin.Email;
        return RedirectToAction("Login", "Account");
    }
}
