using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;

namespace TruckFlow.Controllers;

public class DriversController(ApplicationDbContext db) : BaseController(db)
{
    public async Task<IActionResult> Index(string? search, bool all = false, int page = 1)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        search = CleanSearch(search);

        var query = Db.Drivers.Include(x => x.Vehicle).Where(x => x.CompanyId == companyId);
        if (!all) query = query.Where(x => x.IsActive);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(x => x.FullName.Contains(search) || (x.Phone != null && x.Phone.Contains(search)) ||
                                     (x.Email != null && x.Email.Contains(search)) || x.LicenseNumber.Contains(search));

        var allDrivers = await query.OrderBy(x => x.FullName).ToListAsync();
        ViewData["Title"] = "Водії";
        ViewBag.Search = search;
        ViewBag.ShowAll = all;
        ViewBag.Total = allDrivers.Count;
        return View(PagedResult<Driver>.Create(allDrivers, NormalizePage(page)));
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var driver = await Db.Drivers.Include(x => x.Vehicle).FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (driver is null) return NotFound();

        var vm = new DriverDetailsViewModel
        {
            Driver = driver,
            Orders = await Db.Orders.Include(x => x.Client).Where(x => x.DriverId == id && x.CompanyId == companyId)
                .OrderByDescending(x => x.LoadingDate).Take(20).ToListAsync(),
            Tasks = await Db.Tasks.Where(x => x.DriverId == id && x.CompanyId == companyId)
                .OrderBy(x => x.Status).ThenBy(x => x.DueDate).ToListAsync(),
            Documents = await Db.Documents.Where(x => x.DriverId == id && x.CompanyId == companyId)
                .OrderByDescending(x => x.UploadedAt).ToListAsync()
        };
        ViewData["Title"] = driver.FullName;
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        await LoadVehiclesAsync(companyId.Value);
        ViewData["Title"] = "Новий водій";
        return View(new Driver());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("FullName,Email,Phone,PassportNumber,ForeignPassportNumber,LicenseNumber,LicenseExpiry,VehicleId,IsActive,Notes")] Driver model)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        await ValidateVehicleAsync(model.VehicleId, companyId.Value);
        if (!ModelState.IsValid)
        {
            await LoadVehiclesAsync(companyId.Value);
            ViewData["Title"] = "Новий водій";
            return View(model);
        }

        model.CompanyId = companyId.Value;
        model.FullName = model.FullName.Trim();
        model.Email ??= "";
        model.Phone ??= "";
        model.PassportNumber ??= "";
        model.ForeignPassportNumber ??= "";
        model.Notes ??= "";
        Db.Drivers.Add(model);
        await Db.SaveChangesAsync();
        Success($"Водія {model.FullName} додано.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var driver = await Db.Drivers.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (driver is null) return NotFound();
        await LoadVehiclesAsync(companyId.Value);
        ViewData["Title"] = "Редагування водія";
        return View(driver);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id,
        [Bind("FullName,Email,Phone,PassportNumber,ForeignPassportNumber,LicenseNumber,LicenseExpiry,VehicleId,IsActive,Notes")] Driver model)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var driver = await Db.Drivers.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (driver is null) return NotFound();
        await ValidateVehicleAsync(model.VehicleId, companyId.Value);
        if (!ModelState.IsValid)
        {
            await LoadVehiclesAsync(companyId.Value);
            ViewData["Title"] = "Редагування водія";
            return View(model);
        }

        driver.FullName = model.FullName.Trim();
        driver.Email = model.Email?.Trim() ?? "";
        driver.Phone = model.Phone?.Trim() ?? "";
        driver.PassportNumber = model.PassportNumber?.Trim() ?? "";
        driver.ForeignPassportNumber = model.ForeignPassportNumber?.Trim() ?? "";
        driver.LicenseNumber = model.LicenseNumber.Trim();
        driver.LicenseExpiry = model.LicenseExpiry;
        driver.VehicleId = model.VehicleId;
        driver.IsActive = model.IsActive;
        driver.Notes = model.Notes ?? "";
        await Db.SaveChangesAsync();
        Success("Дані водія оновлено.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var driver = await Db.Drivers.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (driver is null) return NotFound();

        if (await Db.Orders.AnyAsync(x => x.DriverId == id) || await Db.Tasks.AnyAsync(x => x.DriverId == id))
        {
            Error("Водія не можна видалити, бо він використовується в замовленнях або завданнях. Замість видалення зробіть його неактивним.");
            return RedirectToAction(nameof(Details), new { id });
        }

        foreach (var doc in await Db.Documents.Where(x => x.DriverId == id).ToListAsync()) doc.DriverId = null;
        foreach (var calc in await Db.TripCalculations.Where(x => x.DriverId == id).ToListAsync()) calc.DriverId = null;
        Db.Drivers.Remove(driver);
        await Db.SaveChangesAsync();
        Success("Водія видалено.");
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadVehiclesAsync(Guid companyId)
    {
        ViewBag.Vehicles = await Db.Vehicles.Where(x => x.CompanyId == companyId && x.IsActive)
            .OrderBy(x => x.RegistrationNumber).ToListAsync();
    }

    private async Task ValidateVehicleAsync(Guid? vehicleId, Guid companyId)
    {
        if (vehicleId.HasValue && !await Db.Vehicles.AnyAsync(x => x.Id == vehicleId && x.CompanyId == companyId))
            ModelState.AddModelError(nameof(Driver.VehicleId), "Автомобіль не знайдено.");
    }
}
