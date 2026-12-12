using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;

namespace TruckFlow.Controllers;

public class ClientsController(ApplicationDbContext db) : BaseController(db)
{
    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        search = CleanSearch(search);

        var query = Db.Clients.Where(x => x.CompanyId == companyId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(x => x.Name.Contains(search) || x.Phone.Contains(search) ||
                                     x.Email.Contains(search) || x.ContactPerson.Contains(search) ||
                                     x.TaxId.Contains(search));

        var all = await query.OrderBy(x => x.Name).ToListAsync();
        ViewData["Title"] = "Клієнти";
        ViewBag.Search = search;
        ViewBag.Total = all.Count;
        return View(PagedResult<Client>.Create(all, NormalizePage(page)));
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var client = await Db.Clients.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (client is null) return NotFound();

        var orders = await Db.Orders.Include(x => x.Driver).Where(x => x.ClientId == id && x.CompanyId == companyId)
            .OrderByDescending(x => x.LoadingDate).ToListAsync();

        var vm = new ClientDetailsViewModel
        {
            Client = client,
            Orders = orders,
            Revenue = orders.Where(x => x.Status == OrderStatus.Delivered).Sum(x => x.Price),
            Profit = await Db.TripCalculations.Where(x => x.ClientId == id && x.CompanyId == companyId)
                .SumAsync(x => (decimal?)x.NetProfit) ?? 0m
        };
        ViewData["Title"] = client.Name;
        return View(vm);
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewData["Title"] = "Новий клієнт";
        return View(new Client());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,ContactPerson,Phone,Email,Address,TaxId,Notes")] Client model)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Новий клієнт";
            return View(model);
        }

        model.CompanyId = companyId.Value;
        model.Name = model.Name.Trim();
        Db.Clients.Add(model);
        await Db.SaveChangesAsync();
        Success($"Клієнта {model.Name} додано.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var client = await Db.Clients.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (client is null) return NotFound();
        ViewData["Title"] = "Редагування клієнта";
        return View(client);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind("Name,ContactPerson,Phone,Email,Address,TaxId,Notes")] Client model)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var client = await Db.Clients.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (client is null) return NotFound();
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Редагування клієнта";
            return View(model);
        }

        client.Name = model.Name.Trim();
        client.ContactPerson = model.ContactPerson?.Trim() ?? "";
        client.Phone = model.Phone?.Trim() ?? "";
        client.Email = model.Email?.Trim() ?? "";
        client.Address = model.Address?.Trim() ?? "";
        client.TaxId = model.TaxId?.Trim() ?? "";
        client.Notes = model.Notes ?? "";
        await Db.SaveChangesAsync();
        Success("Дані клієнта оновлено.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var client = await Db.Clients.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (client is null) return NotFound();

        if (await Db.Orders.AnyAsync(x => x.ClientId == id))
        {
            Error("Клієнта не можна видалити, бо він має замовлення. Спочатку видаліть або перенесіть замовлення.");
            return RedirectToAction(nameof(Details), new { id });
        }

        Db.Clients.Remove(client);
        await Db.SaveChangesAsync();
        Success("Клієнта видалено.");
        return RedirectToAction(nameof(Index));
    }
}
