using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;
using TruckFlow.Services;

namespace TruckFlow.Controllers;

public class CalculatorController(ApplicationDbContext db) : BaseController(db)
{
    [HttpGet]
    public async Task<IActionResult> Index(Guid? orderId, Guid? clientId, Guid? driverId)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var company = await CurrentCompanyAsync();

        var model = new TripCalculatorViewModel
        {
            FuelConsumption = company?.DefaultFuelConsumption ?? 36m,
            FuelPrice = company?.DefaultFuelPrice ?? 91m,
            DriverPercent = company?.DefaultDriverPercent ?? 15m,
            AmortizationPercent = company?.DefaultAmortizationPercent ?? 10m,
            DriverTax = company?.DefaultDriverTax ?? 400m,
            ClientId = clientId,
            DriverId = driverId
        };

        if (orderId.HasValue)
        {
            var order = await Db.Orders.Include(x => x.Driver).Include(x => x.Client)
                .FirstOrDefaultAsync(x => x.Id == orderId && x.CompanyId == companyId);
            if (order is not null)
            {
                model.OrderId = order.Id;
                model.ClientId = order.ClientId;
                model.DriverId = order.DriverId;
                model.Route = $"{order.Origin} — {order.Destination}";
                model.Freight = order.Price;
                model.Distance = order.Distance;
                model.DriverName = order.Driver?.FullName ?? "";
                model.Phone = order.Driver?.Phone ?? "";
                model.Comment = $"Розрахунок для замовлення {order.OrderNumber}";
            }
        }

        await LoadAsync(companyId.Value, model);
        ViewData["Title"] = "Розрахунок рейсу";
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(TripCalculatorViewModel model, string? action)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();

        var numbers = new[]
        {
            model.Freight, model.Distance, model.FuelConsumption, model.FuelPrice, model.DeliveryDistance,
            model.DeliveryFuelConsumption, model.DeliveryFuelPrice, model.AmortizationPercent, model.LogisticSalary,
            model.DriverPercent, model.DriverTax, model.TollRoads, model.LoadingUnloading, model.DocumentsCustoms,
            model.Downtime, model.OtherExpenses
        };
        if (numbers.Any(x => x < 0))
            ModelState.AddModelError("", "Числові значення не можуть бути від'ємними.");

        if (model.OrderId.HasValue && !await Db.Orders.AnyAsync(x => x.Id == model.OrderId && x.CompanyId == companyId))
            ModelState.AddModelError(nameof(model.OrderId), "Замовлення не знайдено.");
        if (model.ClientId.HasValue && !await Db.Clients.AnyAsync(x => x.Id == model.ClientId && x.CompanyId == companyId))
            ModelState.AddModelError(nameof(model.ClientId), "Клієнта не знайдено.");
        if (model.DriverId.HasValue && !await Db.Drivers.AnyAsync(x => x.Id == model.DriverId && x.CompanyId == companyId))
            ModelState.AddModelError(nameof(model.DriverId), "Водія не знайдено.");

        model.Result = TripCalculator.Calculate(model.ToInput());

        if (action == "save" && ModelState.IsValid)
        {
            Db.TripCalculations.Add(ToHistory(model, companyId.Value));
            await Db.SaveChangesAsync();
            Success("Розрахунок збережено в історію.");
            await LoadAsync(companyId.Value, model);
            return RedirectToAction(nameof(Index));
        }

        await LoadAsync(companyId.Value, model);
        ViewData["Title"] = "Розрахунок рейсу";
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var item = await Db.TripCalculations.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (item is null) return NotFound();
        Db.TripCalculations.Remove(item);
        await Db.SaveChangesAsync();
        Success("Розрахунок видалено з історії.");
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadAsync(Guid companyId, TripCalculatorViewModel model)
    {
        model.History = await Db.TripCalculations.Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.CreatedAt).Take(50).ToListAsync();
        model.Clients = await Db.Clients.Where(x => x.CompanyId == companyId).OrderBy(x => x.Name).ToListAsync();
        model.Drivers = await Db.Drivers.Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.FullName).ToListAsync();
        model.Orders = await Db.Orders.Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.LoadingDate).Take(100).ToListAsync();
    }

    private static TripCalculation ToHistory(TripCalculatorViewModel m, Guid companyId) => new()
    {
        CompanyId = companyId,
        OrderId = m.OrderId,
        ClientId = m.ClientId,
        DriverId = m.DriverId,
        Route = m.Route?.Trim() ?? "",
        DriverName = m.DriverName?.Trim() ?? "",
        Phone = m.Phone?.Trim() ?? "",
        Comment = m.Comment?.Trim() ?? "",
        Freight = m.Freight,
        Distance = m.Distance,
        FuelConsumption = m.FuelConsumption,
        FuelPrice = m.FuelPrice,
        DeliveryDistance = m.DeliveryDistance,
        DeliveryFuelConsumption = m.DeliveryFuelConsumption,
        DeliveryFuelPrice = m.DeliveryFuelPrice,
        AmortizationPercent = m.AmortizationPercent,
        LogisticSalary = m.LogisticSalary,
        DriverPercent = m.DriverPercent,
        DriverTax = m.DriverTax,
        TollRoads = m.TollRoads,
        LoadingUnloading = m.LoadingUnloading,
        DocumentsCustoms = m.DocumentsCustoms,
        Downtime = m.Downtime,
        OtherExpenses = m.OtherExpenses,
        DriverGross = m.Result!.DriverGross,
        DriverNet = m.Result.DriverNet,
        Fuel = m.Result.Fuel,
        Amortization = m.Result.Amortization,
        TotalExpenses = m.Result.TotalExpenses,
        NetProfit = m.Result.NetProfit,
        ProfitAfterReserve = m.Result.ProfitAfterReserve,
        RatePerKm = m.Result.RatePerKm,
        ProfitPerKm = m.Result.ProfitPerKm,
        ProfitabilityPercent = m.Result.ProfitabilityPercent,
        MinimumRatePerKm = m.Result.MinimumRatePerKm,
        Status = m.Result.Status
    };
}
