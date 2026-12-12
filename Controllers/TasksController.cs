using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;
using TaskStatus = TruckFlow.Models.TaskStatus;

namespace TruckFlow.Controllers;

public class TasksController(ApplicationDbContext db) : BaseController(db)
{
    public async Task<IActionResult> Index(TaskStatus? status, Guid? driverId, bool overdue = false, int page = 1)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();

        var query = Db.Tasks.Include(x => x.Driver).Include(x => x.Order).Where(x => x.CompanyId == companyId);
        if (status.HasValue) query = query.Where(x => x.Status == status);
        if (driverId.HasValue) query = query.Where(x => x.DriverId == driverId);
        if (overdue) query = query.Where(x => x.Status != TaskStatus.Done && x.DueDate < DateTime.Today);

        var tasks = await query.OrderBy(x => x.Status).ThenBy(x => x.DueDate).ToListAsync();
        ViewData["Title"] = "Завдання";
        ViewBag.Drivers = await Db.Drivers.Where(x => x.CompanyId == companyId).OrderBy(x => x.FullName).ToListAsync();
        ViewBag.Status = status;
        ViewBag.DriverId = driverId;
        ViewBag.Overdue = overdue;
        return View(PagedResult<TripTask>.Create(tasks, NormalizePage(page), 20));
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid? orderId, Guid? driverId)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        await LoadLookupsAsync(companyId.Value);
        ViewData["Title"] = "Нове завдання";
        return View(new TripTask { OrderId = orderId, DriverId = driverId, DueDate = DateTime.Today.AddDays(1) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Details,DueDate,Priority,Status,OrderId,DriverId")] TripTask model)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        await ValidateLinksAsync(model, companyId.Value);
        if (!ModelState.IsValid)
        {
            await LoadLookupsAsync(companyId.Value);
            ViewData["Title"] = "Нове завдання";
            return View(model);
        }

        model.CompanyId = companyId.Value;
        model.Title = model.Title.Trim();
        model.Details ??= "";
        model.CompletedAt = model.Status == TaskStatus.Done ? DateTime.Now : null;
        Db.Tasks.Add(model);
        await Db.SaveChangesAsync();
        Success("Завдання створено.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var task = await Db.Tasks.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (task is null) return NotFound();
        await LoadLookupsAsync(companyId.Value);
        ViewData["Title"] = "Редагування завдання";
        return View(task);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id,
        [Bind("Title,Details,DueDate,Priority,Status,OrderId,DriverId")] TripTask model)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var task = await Db.Tasks.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (task is null) return NotFound();
        await ValidateLinksAsync(model, companyId.Value);
        if (!ModelState.IsValid)
        {
            await LoadLookupsAsync(companyId.Value);
            ViewData["Title"] = "Редагування завдання";
            return View(model);
        }

        task.Title = model.Title.Trim();
        task.Details = model.Details ?? "";
        task.DueDate = model.DueDate;
        task.Priority = model.Priority;
        task.Status = model.Status;
        task.OrderId = model.OrderId;
        task.DriverId = model.DriverId;
        task.CompletedAt = model.Status == TaskStatus.Done ? task.CompletedAt ?? DateTime.Now : null;
        await Db.SaveChangesAsync();
        Success("Завдання оновлено.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(Guid id, TaskStatus status)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var task = await Db.Tasks.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (task is null) return NotFound();

        task.Status = status;
        task.CompletedAt = status == TaskStatus.Done ? DateTime.Now : null;
        await Db.SaveChangesAsync();
        Success("Статус завдання змінено.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var task = await Db.Tasks.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (task is null) return NotFound();
        Db.Tasks.Remove(task);
        await Db.SaveChangesAsync();
        Success("Завдання видалено.");
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadLookupsAsync(Guid companyId)
    {
        ViewBag.Drivers = await Db.Drivers.Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.FullName).ToListAsync();
        ViewBag.Orders = await Db.Orders.Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.LoadingDate).Take(100).ToListAsync();
    }

    private async Task ValidateLinksAsync(TripTask model, Guid companyId)
    {
        if (model.DriverId.HasValue && !await Db.Drivers.AnyAsync(x => x.Id == model.DriverId && x.CompanyId == companyId))
            ModelState.AddModelError(nameof(model.DriverId), "Водія не знайдено.");
        if (model.OrderId.HasValue && !await Db.Orders.AnyAsync(x => x.Id == model.OrderId && x.CompanyId == companyId))
            ModelState.AddModelError(nameof(model.OrderId), "Замовлення не знайдено.");
    }
}
