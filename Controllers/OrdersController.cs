using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;
using TruckFlow.Services;

namespace TruckFlow.Controllers;

public class OrdersController(ApplicationDbContext db) : BaseController(db)
{
    public async Task<IActionResult> Index(string? search, OrderStatus? status, Guid? clientId, int page = 1)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();

        search = CleanSearch(search);
        var query = Db.Orders.Include(x => x.Client).Include(x => x.Driver).Include(x => x.Vehicle)
            .Where(x => x.CompanyId == companyId);

        if (!string.IsNullOrEmpty(search))
            query = query.Where(x => x.OrderNumber.Contains(search) || x.Cargo.Contains(search) ||
                                     x.Origin.Contains(search) || x.Destination.Contains(search) ||
                                     (x.Client != null && x.Client.Name.Contains(search)));
        if (status.HasValue) query = query.Where(x => x.Status == status);
        if (clientId.HasValue) query = query.Where(x => x.ClientId == clientId);

        var ordered = await query.OrderByDescending(x => x.LoadingDate).ThenByDescending(x => x.CreatedAt).ToListAsync();

        var vm = new OrdersIndexViewModel
        {
            Orders = PagedResult<TransportOrder>.Create(ordered, NormalizePage(page)),
            Search = search,
            Status = status,
            ClientId = clientId,
            Clients = await Db.Clients.Where(x => x.CompanyId == companyId).OrderBy(x => x.Name).ToListAsync(),
            TotalAll = await Db.Orders.CountAsync(x => x.CompanyId == companyId),
            ActiveCount = await Db.Orders.CountAsync(x => x.CompanyId == companyId &&
                (x.Status == OrderStatus.Planned || x.Status == OrderStatus.InTransit)),
            DeliveredCount = await Db.Orders.CountAsync(x => x.CompanyId == companyId && x.Status == OrderStatus.Delivered),
            DeliveredRevenue = await Db.Orders.Where(x => x.CompanyId == companyId && x.Status == OrderStatus.Delivered)
                .SumAsync(x => (decimal?)x.Price) ?? 0m
        };

        ViewData["Title"] = "Замовлення";
        return View(vm);
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();

        var order = await Db.Orders.Include(x => x.Client).Include(x => x.Driver).ThenInclude(x => x!.Vehicle)
            .Include(x => x.Vehicle).FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (order is null) return NotFound();

        var vm = new OrderDetailsViewModel
        {
            Order = order,
            History = await Db.OrderStatusChanges.Where(x => x.OrderId == id && x.CompanyId == companyId)
                .OrderByDescending(x => x.ChangedAt).ToListAsync(),
            Calculations = await Db.TripCalculations.Where(x => x.OrderId == id && x.CompanyId == companyId)
                .OrderByDescending(x => x.CreatedAt).ToListAsync(),
            Tasks = await Db.Tasks.Include(x => x.Driver).Where(x => x.OrderId == id && x.CompanyId == companyId).ToListAsync(),
            Drivers = await Db.Drivers.Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.FullName).ToListAsync(),
            Vehicles = await Db.Vehicles.Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.RegistrationNumber).ToListAsync()
        };

        ViewData["Title"] = "Замовлення " + order.OrderNumber;
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid? clientId, Guid? calculationId)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        await LoadLookupsAsync(companyId.Value);

        var model = new OrderInput { OrderNumber = await NextOrderNumberAsync(companyId.Value), ClientId = clientId };
        if (calculationId.HasValue)
        {
            var calc = await Db.TripCalculations.FirstOrDefaultAsync(x => x.Id == calculationId && x.CompanyId == companyId);
            if (calc is not null)
            {
                model.ClientId = calc.ClientId;
                model.DriverId = calc.DriverId;
                model.Price = calc.Freight;
                model.Distance = calc.Distance;
                model.Notes = $"Створено з розрахунку від {calc.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}.";
                var parts = calc.Route.Split('—', '-', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    model.Origin = parts[0];
                    model.Destination = parts[^1];
                }
            }
        }

        ViewData["Title"] = "Нове замовлення";
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OrderInput model)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        await ValidateLinksAsync(model, companyId.Value);
        if (!ModelState.IsValid)
        {
            await LoadLookupsAsync(companyId.Value);
            ViewData["Title"] = "Нове замовлення";
            return View(model);
        }

        var order = new TransportOrder
        {
            CompanyId = companyId.Value,
            OrderNumber = string.IsNullOrWhiteSpace(model.OrderNumber) ? await NextOrderNumberAsync(companyId.Value) : model.OrderNumber.Trim(),
            Cargo = model.Cargo.Trim(),
            Origin = model.Origin.Trim(),
            Destination = model.Destination.Trim(),
            LoadingDate = model.LoadingDate,
            DeliveryDate = model.DeliveryDate,
            Distance = model.Distance,
            Price = model.Price,
            Status = model.Status,
            ClientId = model.ClientId,
            DriverId = model.DriverId,
            VehicleId = model.VehicleId,
            Notes = model.Notes?.Trim() ?? "",
            DeliveredAt = model.Status == OrderStatus.Delivered ? DateTime.Now : null
        };

        if (await Db.Orders.AnyAsync(x => x.CompanyId == companyId && x.OrderNumber == order.OrderNumber))
        {
            ModelState.AddModelError(nameof(model.OrderNumber), "Замовлення з таким номером уже існує.");
            await LoadLookupsAsync(companyId.Value);
            ViewData["Title"] = "Нове замовлення";
            return View(model);
        }

        Db.Orders.Add(order);
        await Db.SaveChangesAsync();
        await AddHistoryAsync(order, order.Status, "Замовлення створено");
        await Db.SaveChangesAsync();

        Success($"Замовлення {order.OrderNumber} створено.");
        return RedirectToAction(nameof(Details), new { id = order.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var order = await Db.Orders.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (order is null) return NotFound();
        await LoadLookupsAsync(companyId.Value);
        ViewData["Title"] = "Редагування замовлення";
        ViewData["OrderId"] = order.Id;
        return View(OrderInput.From(order));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, OrderInput model)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var order = await Db.Orders.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (order is null) return NotFound();
        await ValidateLinksAsync(model, companyId.Value);

        if (string.IsNullOrWhiteSpace(model.OrderNumber))
            ModelState.AddModelError(nameof(model.OrderNumber), "Вкажіть номер замовлення.");
        else if (await Db.Orders.AnyAsync(x => x.CompanyId == companyId && x.OrderNumber == model.OrderNumber.Trim() && x.Id != id))
            ModelState.AddModelError(nameof(model.OrderNumber), "Замовлення з таким номером уже існує.");

        if (!ModelState.IsValid)
        {
            await LoadLookupsAsync(companyId.Value);
            ViewData["Title"] = "Редагування замовлення";
            ViewData["OrderId"] = id;
            return View(model);
        }

        var oldStatus = order.Status;
        order.OrderNumber = model.OrderNumber.Trim();
        order.Cargo = model.Cargo.Trim();
        order.Origin = model.Origin.Trim();
        order.Destination = model.Destination.Trim();
        order.LoadingDate = model.LoadingDate;
        order.DeliveryDate = model.DeliveryDate;
        order.Distance = model.Distance;
        order.Price = model.Price;
        order.Status = model.Status;
        order.ClientId = model.ClientId;
        order.DriverId = model.DriverId;
        order.VehicleId = model.VehicleId;
        order.Notes = model.Notes?.Trim() ?? "";
        if (model.Status == OrderStatus.Delivered && order.DeliveredAt is null) order.DeliveredAt = DateTime.Now;
        if (model.Status != OrderStatus.Delivered) order.DeliveredAt = null;

        if (oldStatus != order.Status)
            await AddHistoryAsync(order, order.Status, "Статус змінено через редагування");

        await Db.SaveChangesAsync();
        Success("Замовлення оновлено.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(Guid id, OrderStatus status, string? note)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var order = await Db.Orders.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (order is null) return NotFound();

        if (order.Status != status)
        {
            order.Status = status;
            order.DeliveredAt = status == OrderStatus.Delivered ? DateTime.Now : null;
            await AddHistoryAsync(order, status, string.IsNullOrWhiteSpace(note) ? "Зміна статусу" : note.Trim());
            await Db.SaveChangesAsync();
            Success("Статус замовлення змінено.");
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(Guid id, Guid? driverId, Guid? vehicleId)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var order = await Db.Orders.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (order is null) return NotFound();

        if (driverId.HasValue && !await Db.Drivers.AnyAsync(x => x.Id == driverId && x.CompanyId == companyId))
            return NotFound();
        if (vehicleId.HasValue && !await Db.Vehicles.AnyAsync(x => x.Id == vehicleId && x.CompanyId == companyId))
            return NotFound();

        order.DriverId = driverId;
        order.VehicleId = vehicleId;
        await AddHistoryAsync(order, order.Status, "Оновлено призначення водія/автомобіля");
        await Db.SaveChangesAsync();
        Success("Призначення оновлено.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var order = await Db.Orders.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (order is null) return NotFound();

        foreach (var calc in await Db.TripCalculations.Where(x => x.OrderId == id).ToListAsync()) calc.OrderId = null;
        foreach (var task in await Db.Tasks.Where(x => x.OrderId == id).ToListAsync()) task.OrderId = null;
        Db.Orders.Remove(order);
        await Db.SaveChangesAsync();
        Success("Замовлення видалено.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> RouteSheet(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var order = await Db.Orders.Include(x => x.Client).Include(x => x.Driver).Include(x => x.Vehicle)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (order is null) return NotFound();
        ViewBag.Company = await CurrentCompanyAsync();
        ViewData["Title"] = "Маршрутний лист";
        return View(order);
    }

    public async Task<IActionResult> Export(string? search, OrderStatus? status, Guid? clientId)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        search = CleanSearch(search);
        var query = Db.Orders.Include(x => x.Client).Include(x => x.Driver).Include(x => x.Vehicle)
            .Where(x => x.CompanyId == companyId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(x => x.OrderNumber.Contains(search) || x.Cargo.Contains(search) ||
                                     x.Origin.Contains(search) || x.Destination.Contains(search));
        if (status.HasValue) query = query.Where(x => x.Status == status);
        if (clientId.HasValue) query = query.Where(x => x.ClientId == clientId);

        var orders = await query.OrderByDescending(x => x.LoadingDate).ToListAsync();
        var rows = orders.Select(o => (IReadOnlyList<string?>)new[]
        {
            o.OrderNumber, o.LoadingDate.ToDate(), o.Client?.Name, o.Cargo, o.Origin, o.Destination,
            o.Distance.ToString("0.##"), o.Price.ToString("0.00"), o.Status.ToLabel(), o.Driver?.FullName, o.Vehicle?.RegistrationNumber
        }).ToList();

        return Csv.Build($"orders-{DateTime.Now:yyyyMMdd-HHmm}.csv",
            new[] { "Номер", "Дата", "Клієнт", "Вантаж", "Звідки", "Куди", "Км", "Вартість", "Статус", "Водій", "Авто" }, rows);
    }

    private async Task LoadLookupsAsync(Guid companyId)
    {
        ViewBag.Clients = await Db.Clients.Where(x => x.CompanyId == companyId).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Drivers = await Db.Drivers.Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.FullName).ToListAsync();
        ViewBag.Vehicles = await Db.Vehicles.Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.RegistrationNumber).ToListAsync();
    }

    private async Task ValidateLinksAsync(OrderInput model, Guid companyId)
    {
        if (model.ClientId.HasValue && !await Db.Clients.AnyAsync(x => x.Id == model.ClientId && x.CompanyId == companyId))
            ModelState.AddModelError(nameof(model.ClientId), "Клієнта не знайдено.");
        if (model.DriverId.HasValue && !await Db.Drivers.AnyAsync(x => x.Id == model.DriverId && x.CompanyId == companyId))
            ModelState.AddModelError(nameof(model.DriverId), "Водія не знайдено.");
        if (model.VehicleId.HasValue && !await Db.Vehicles.AnyAsync(x => x.Id == model.VehicleId && x.CompanyId == companyId))
            ModelState.AddModelError(nameof(model.VehicleId), "Автомобіль не знайдено.");
        if (model.DeliveryDate.HasValue && model.DeliveryDate < model.LoadingDate)
            ModelState.AddModelError(nameof(model.DeliveryDate), "Дата доставки не може бути раніше завантаження.");
    }

    private async Task<string> NextOrderNumberAsync(Guid companyId)
    {
        var prefix = $"TF-{DateTime.Today.Year}-";
        var existing = await Db.Orders.Where(x => x.CompanyId == companyId && x.OrderNumber.StartsWith(prefix))
            .Select(x => x.OrderNumber).ToListAsync();
        var max = 0;
        foreach (var number in existing)
            if (int.TryParse(number[prefix.Length..], out var value) && value > max) max = value;
        return prefix + (max + 1).ToString("D4");
    }

    private async Task AddHistoryAsync(TransportOrder order, OrderStatus status, string note)
    {
        Db.OrderStatusChanges.Add(new OrderStatusChange
        {
            CompanyId = order.CompanyId,
            OrderId = order.Id,
            Status = status,
            Note = note,
            ChangedBy = User.Identity?.Name ?? "system",
            ChangedAt = DateTime.Now
        });
        await Task.CompletedTask;
    }
}
