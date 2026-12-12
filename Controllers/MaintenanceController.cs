using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;

namespace TruckFlow.Controllers;

public class MaintenanceController(ApplicationDbContext db) : BaseController(db)
{
    public async Task<IActionResult> Index(Guid? vehicleId, bool upcoming = false, int page = 1)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();

        var query = Db.MaintenanceRecords.Include(x => x.Vehicle).Where(x => x.CompanyId == companyId);
        if (vehicleId.HasValue) query = query.Where(x => x.VehicleId == vehicleId);
        if (upcoming)
        {
            var today = DateTime.Today;
            query = query.Where(x => x.NextServiceDate != null && x.NextServiceDate >= today && x.NextServiceDate <= today.AddDays(60));
        }

        var records = await query.OrderBy(x => x.NextServiceDate == null).ThenBy(x => x.NextServiceDate)
            .ThenByDescending(x => x.ServiceDate).ToListAsync();
        ViewData["Title"] = "Техобслуговування";
        ViewBag.Vehicles = await Db.Vehicles.Where(x => x.CompanyId == companyId).OrderBy(x => x.RegistrationNumber).ToListAsync();
        ViewBag.VehicleId = vehicleId;
        ViewBag.Upcoming = upcoming;
        return View(PagedResult<MaintenanceRecord>.Create(records, NormalizePage(page), 20));
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid? vehicleId)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        await LoadVehiclesAsync(companyId.Value);
        ViewData["Title"] = "Новий запис ТО";
        return View(new MaintenanceRecord { VehicleId = vehicleId ?? Guid.Empty });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("VehicleId,Description,ServiceDate,Cost,Mileage,NextServiceDate,Notes")] MaintenanceRecord model)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        await ValidateVehicleAsync(model.VehicleId, companyId.Value);
        if (model.NextServiceDate.HasValue && model.NextServiceDate < model.ServiceDate)
            ModelState.AddModelError(nameof(model.NextServiceDate), "Наступне ТО не може бути раніше поточного.");
        if (!ModelState.IsValid)
        {
            await LoadVehiclesAsync(companyId.Value);
            ViewData["Title"] = "Новий запис ТО";
            return View(model);
        }

        model.CompanyId = companyId.Value;
        Db.MaintenanceRecords.Add(model);
        await Db.SaveChangesAsync();
        Success("Запис ТО додано.");
        return RedirectToAction(nameof(Index), new { vehicleId = model.VehicleId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var record = await Db.MaintenanceRecords.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (record is null) return NotFound();
        await LoadVehiclesAsync(companyId.Value);
        ViewData["Title"] = "Редагування ТО";
        return View(record);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id,
        [Bind("VehicleId,Description,ServiceDate,Cost,Mileage,NextServiceDate,Notes")] MaintenanceRecord model)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var record = await Db.MaintenanceRecords.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (record is null) return NotFound();
        await ValidateVehicleAsync(model.VehicleId, companyId.Value);
        if (!ModelState.IsValid)
        {
            await LoadVehiclesAsync(companyId.Value);
            ViewData["Title"] = "Редагування ТО";
            return View(model);
        }

        record.VehicleId = model.VehicleId;
        record.Description = model.Description.Trim();
        record.ServiceDate = model.ServiceDate;
        record.Cost = model.Cost;
        record.Mileage = model.Mileage;
        record.NextServiceDate = model.NextServiceDate;
        record.Notes = model.Notes ?? "";
        await Db.SaveChangesAsync();
        Success("Запис ТО оновлено.");
        return RedirectToAction(nameof(Index), new { vehicleId = record.VehicleId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var record = await Db.MaintenanceRecords.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (record is null) return NotFound();
        Db.MaintenanceRecords.Remove(record);
        await Db.SaveChangesAsync();
        Success("Запис ТО видалено.");
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadVehiclesAsync(Guid companyId) =>
        ViewBag.Vehicles = await Db.Vehicles.Where(x => x.CompanyId == companyId).OrderBy(x => x.RegistrationNumber).ToListAsync();

    private async Task ValidateVehicleAsync(Guid vehicleId, Guid companyId)
    {
        if (!await Db.Vehicles.AnyAsync(x => x.Id == vehicleId && x.CompanyId == companyId))
            ModelState.AddModelError(nameof(MaintenanceRecord.VehicleId), "Автомобіль не знайдено.");
    }
}
