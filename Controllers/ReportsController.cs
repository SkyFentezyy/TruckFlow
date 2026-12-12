using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;
using TruckFlow.Services;

namespace TruckFlow.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class ReportsController(ApplicationDbContext db) : BaseController(db)
{
    public async Task<IActionResult> Index(DateTime? from, DateTime? to)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        return View(await BuildAsync(companyId.Value, from, to));
    }

    public async Task<IActionResult> Export(DateTime? from, DateTime? to)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var vm = await BuildAsync(companyId.Value, from, to);
        var rows = vm.Calculations.Select(c => (IReadOnlyList<string?>)new[]
        {
            c.CreatedAt.ToLocalTime().ToDateTime(), c.Route, c.DriverName, c.Freight.ToString("0.00"),
            c.TotalExpenses.ToString("0.00"), c.NetProfit.ToString("0.00"), c.ProfitabilityPercent.ToString("0.0"),
            c.Status
        }).ToList();

        return Csv.Build($"report-{vm.From:yyyyMMdd}-{vm.To:yyyyMMdd}.csv",
            new[] { "Дата", "Маршрут", "Водій", "Фрахт", "Витрати", "Прибуток", "Рентабельність %", "Статус" }, rows);
    }

    private async Task<ReportsViewModel> BuildAsync(Guid companyId, DateTime? from, DateTime? to)
    {
        var first = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var start = (from ?? first).Date;
        var end = (to ?? DateTime.Today).Date;
        if (end < start) (start, end) = (end, start);
        var endExclusive = end.AddDays(1);

        var utcStart = DateTime.SpecifyKind(start, DateTimeKind.Utc);
        var utcEndExclusive = DateTime.SpecifyKind(endExclusive, DateTimeKind.Utc);

        var orders = await Db.Orders.Include(x => x.Client).Include(x => x.Driver)
            .Where(x => x.CompanyId == companyId &&
                        (x.DeliveredAt ?? x.LoadingDate) >= start && (x.DeliveredAt ?? x.LoadingDate) < endExclusive)
            .OrderByDescending(x => x.LoadingDate).ToListAsync();

        var calculations = await Db.TripCalculations.Where(x => x.CompanyId == companyId &&
                x.CreatedAt >= utcStart && x.CreatedAt < utcEndExclusive)
            .OrderByDescending(x => x.CreatedAt).ToListAsync();

        var clients = await Db.Clients.Where(x => x.CompanyId == companyId).ToListAsync();
        var drivers = await Db.Drivers.Where(x => x.CompanyId == companyId).ToListAsync();

        var byClient = calculations
            .GroupBy(x => clients.FirstOrDefault(c => c.Id == x.ClientId)?.Name ?? "Без клієнта")
            .Select(g => new GroupRow
            {
                Name = g.Key,
                Count = g.Count(),
                Revenue = g.Sum(x => x.Freight),
                Profit = g.Sum(x => x.NetProfit)
            }).OrderByDescending(x => x.Revenue).ToList();

        var byDriver = calculations
            .GroupBy(x => drivers.FirstOrDefault(d => d.Id == x.DriverId)?.FullName ??
                          (string.IsNullOrWhiteSpace(x.DriverName) ? "Без водія" : x.DriverName))
            .Select(g => new GroupRow
            {
                Name = g.Key,
                Count = g.Count(),
                Revenue = g.Sum(x => x.Freight),
                Profit = g.Sum(x => x.NetProfit)
            }).OrderByDescending(x => x.Revenue).ToList();

        var byRoute = calculations
            .GroupBy(x => string.IsNullOrWhiteSpace(x.Route) ? "Без маршруту" : x.Route)
            .Select(g => new GroupRow
            {
                Name = g.Key,
                Count = g.Count(),
                Revenue = g.Sum(x => x.Freight),
                Profit = g.Sum(x => x.NetProfit)
            }).OrderByDescending(x => x.Revenue).Take(15).ToList();

        var delivered = orders.Where(x => x.Status == OrderStatus.Delivered).ToList();

        return new ReportsViewModel
        {
            From = start,
            To = end,
            OrdersTotal = orders.Count,
            OrdersDelivered = delivered.Count,
            DeliveredRevenue = delivered.Sum(x => x.Price),
            CalculationsCount = calculations.Count,
            CalculationFreight = calculations.Sum(x => x.Freight),
            CalculationExpenses = calculations.Sum(x => x.TotalExpenses),
            CalculationProfit = calculations.Sum(x => x.NetProfit),
            DeliveredOrders = delivered.Take(50).ToList(),
            Calculations = calculations.Take(50).ToList(),
            ByClient = byClient,
            ByDriver = byDriver,
            ByRoute = byRoute
        };
    }
}
