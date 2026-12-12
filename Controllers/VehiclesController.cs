using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;

namespace TruckFlow.Controllers;

public class VehiclesController(ApplicationDbContext db) : BaseController(db)
{
    public async Task<IActionResult> Index(string? search, bool all = false, int page = 1)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        search = CleanSearch(search);

        var query = Db.Vehicles.Where(x => x.CompanyId == companyId);
        if (!all) query = query.Where(x => x.IsActive);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(x => x.RegistrationNumber.Contains(search) || x.MakeModel.Contains(search) ||
                                     x.Type.Contains(search));

        var vehicles = await query.OrderBy(x => x.RegistrationNumber).ToListAsync();
        ViewData["Title"] = "Автопарк";
        ViewBag.Search = search;
        ViewBag.ShowAll = all;
        ViewBag.Total = vehicles.Count;
        return View(PagedResult<Vehicle>.Create(vehicles, NormalizePage(page)));
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var vehicle = await Db.Vehicles.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (vehicle is null) return NotFound();

        var vm = new VehicleDetailsViewModel
        {
            Vehicle = vehicle,
            Orders = await Db.Orders.Include(x => x.Client).Include(x => x.Driver)
                .Where(x => x.VehicleId == id && x.CompanyId == companyId)
                .OrderByDescending(x => x.LoadingDate).Take(20).ToListAsync(),
            Maintenance = await Db.MaintenanceRecords.Where(x => x.VehicleId == id && x.CompanyId == companyId)
                .OrderByDescending(x => x.ServiceDate).ToListAsync(),
            Documents = await Db.Documents.Where(x => x.VehicleId == id && x.CompanyId == companyId)
                .OrderByDescending(x => x.UploadedAt).ToListAsync()
        };
        ViewData["Title"] = vehicle.RegistrationNumber;
        return View(vm);
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewData["Title"] = "Новий автомобіль";
        return View(new Vehicle());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("RegistrationNumber,MakeModel,Type,Year,Mileage,IsActive,Notes")] Vehicle model)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        if (model.Year is < 1950 or > 2100 && model.Year != 0)
            ModelState.AddModelError(nameof(model.Year), "Некоректний рік.");
        if (await Db.Vehicles.AnyAsync(x => x.CompanyId == companyId && x.RegistrationNumber == model.RegistrationNumber.Trim()))
            ModelState.AddModelError(nameof(model.RegistrationNumber), "Автомобіль з таким номером уже є.");
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Новий автомобіль";
            return View(model);
        }

        model.CompanyId = companyId.Value;
        model.RegistrationNumber = model.RegistrationNumber.Trim().ToUpperInvariant();
        model.MakeModel = model.MakeModel.Trim();
        model.Type ??= "";
        model.Notes ??= "";
        Db.Vehicles.Add(model);
        await Db.SaveChangesAsync();
        Success($"Автомобіль {model.RegistrationNumber} додано.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var vehicle = await Db.Vehicles.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (vehicle is null) return NotFound();
        ViewData["Title"] = "Редагування автомобіля";
        return View(vehicle);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind("RegistrationNumber,MakeModel,Type,Year,Mileage,IsActive,Notes")] Vehicle model)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var vehicle = await Db.Vehicles.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (vehicle is null) return NotFound();
        if (await Db.Vehicles.AnyAsync(x => x.CompanyId == companyId && x.RegistrationNumber == model.RegistrationNumber.Trim() && x.Id != id))
            ModelState.AddModelError(nameof(model.RegistrationNumber), "Автомобіль з таким номером уже є.");
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Редагування автомобіля";
            return View(model);
        }

        vehicle.RegistrationNumber = model.RegistrationNumber.Trim().ToUpperInvariant();
        vehicle.MakeModel = model.MakeModel.Trim();
        vehicle.Type = model.Type?.Trim() ?? "";
        vehicle.Year = model.Year;
        vehicle.Mileage = model.Mileage;
        vehicle.IsActive = model.IsActive;
        vehicle.Notes = model.Notes ?? "";
        await Db.SaveChangesAsync();
        Success("Дані автомобіля оновлено.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var vehicle = await Db.Vehicles.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (vehicle is null) return NotFound();

        if (await Db.Orders.AnyAsync(x => x.VehicleId == id) || await Db.MaintenanceRecords.AnyAsync(x => x.VehicleId == id) ||
            await Db.Documents.AnyAsync(x => x.VehicleId == id) || await Db.Drivers.AnyAsync(x => x.VehicleId == id))
        {
            Error("Автомобіль не можна видалити, бо він використовується в замовленнях, ТО, документах або закріплений за водієм. Зробіть його неактивним.");
            return RedirectToAction(nameof(Details), new { id });
        }

        Db.Vehicles.Remove(vehicle);
        await Db.SaveChangesAsync();
        Success("Автомобіль видалено.");
        return RedirectToAction(nameof(Index));
    }
}
