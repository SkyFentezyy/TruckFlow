using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;
using TruckFlow.Services;

namespace TruckFlow.Controllers;

public class CompanySettingsInput
{
    [Required(ErrorMessage = "Вкажіть назву компанії"), MaxLength(180), Display(Name = "Назва компанії")]
    public string Name { get; set; } = "";
    [MaxLength(40), Display(Name = "Телефон")] public string Phone { get; set; } = "";
    [MaxLength(160), OptionalEmailAddress, Display(Name = "Email")] public string Email { get; set; } = "";
    [MaxLength(220), Display(Name = "Адреса")] public string Address { get; set; } = "";
    [MaxLength(10), Display(Name = "Валюта")] public string Currency { get; set; } = "грн";

    [Range(0, 9999, ErrorMessage = "Некоректне значення"), Display(Name = "Пальне за замовчуванням, л/100 км")] public decimal DefaultFuelConsumption { get; set; } = 36m;
    [Range(0, 999999, ErrorMessage = "Некоректне значення"), Display(Name = "Ціна пального за замовчуванням, ₴/л")] public decimal DefaultFuelPrice { get; set; } = 91m;
    [Range(0, 100, ErrorMessage = "Відсоток має бути від 0 до 100"), Display(Name = "Відсоток водія за замовчуванням, %")] public decimal DefaultDriverPercent { get; set; } = 15m;
    [Range(0, 100, ErrorMessage = "Відсоток має бути від 0 до 100"), Display(Name = "Амортизація за замовчуванням, %")] public decimal DefaultAmortizationPercent { get; set; } = 10m;
    [Range(0, 999999, ErrorMessage = "Некоректне значення"), Display(Name = "Податок водія за замовчуванням, ₴")] public decimal DefaultDriverTax { get; set; } = 400m;
}

[Authorize(Roles = AppRoles.Admin)]
public class SettingsController(ApplicationDbContext db, IWebHostEnvironment environment) : BaseController(db)
{
    private static readonly HashSet<string> AllowedLogoExtensions = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp" };

    public async Task<IActionResult> Index()
    {
        var company = await CurrentCompanyAsync();
        if (company is null) return SetupRequired();
        ViewData["Title"] = "Налаштування";
        ViewBag.ActiveUsers = await Db.Users.CountAsync(x => x.CompanyId == company.Id && x.IsActive);
        ViewBag.CompanyId = company.Id;
        ViewBag.LogoPath = company.LogoPath;
        return View(ToInput(company));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CompanySettingsInput model, IFormFile? logo)
    {
        ViewData["Title"] = "Налаштування";
        var company = await CurrentCompanyAsync();
        if (company is null) return SetupRequired();
        ViewBag.CompanyId = company.Id;
        ViewBag.ActiveUsers = await Db.Users.CountAsync(x => x.CompanyId == company.Id && x.IsActive);
        ViewBag.LogoPath = company.LogoPath;

        if (!ModelState.IsValid) return View(model);

        var tracked = await Db.Companies.FirstAsync(x => x.Id == company.Id);
        tracked.Name = model.Name.Trim();
        tracked.Phone = model.Phone.Trim();
        tracked.Email = model.Email.Trim();
        tracked.Address = model.Address.Trim();
        tracked.Currency = string.IsNullOrWhiteSpace(model.Currency) ? "грн" : model.Currency.Trim();
        tracked.DefaultFuelConsumption = model.DefaultFuelConsumption;
        tracked.DefaultFuelPrice = model.DefaultFuelPrice;
        tracked.DefaultDriverPercent = model.DefaultDriverPercent;
        tracked.DefaultAmortizationPercent = model.DefaultAmortizationPercent;
        tracked.DefaultDriverTax = model.DefaultDriverTax;

        if (logo is not null && logo.Length > 0)
        {
            var extension = Path.GetExtension(logo.FileName);
            if (!AllowedLogoExtensions.Contains(extension))
                ModelState.AddModelError("logo", "Логотип має бути PNG, JPG або WEBP.");
            else if (logo.Length > 3 * 1024 * 1024)
                ModelState.AddModelError("logo", "Логотип не більше 3 МБ.");

            if (ModelState.IsValid)
            {
                var directory = Path.Combine(environment.WebRootPath, "uploads", "branding");
                Directory.CreateDirectory(directory);
                var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
                await using var stream = System.IO.File.Create(Path.Combine(directory, fileName));
                await logo.CopyToAsync(stream);
                tracked.LogoPath = $"/uploads/branding/{fileName}";
            }
        }

        if (!ModelState.IsValid) return View(model);

        await Db.SaveChangesAsync();
        Success("Налаштування збережено.");
        return RedirectToAction(nameof(Index));
    }

    private static CompanySettingsInput ToInput(Company company) => new()
    {
        Name = company.Name,
        Phone = company.Phone,
        Email = company.Email,
        Address = company.Address,
        Currency = company.Currency,
        DefaultFuelConsumption = company.DefaultFuelConsumption,
        DefaultFuelPrice = company.DefaultFuelPrice,
        DefaultDriverPercent = company.DefaultDriverPercent,
        DefaultAmortizationPercent = company.DefaultAmortizationPercent,
        DefaultDriverTax = company.DefaultDriverTax
    };
}
