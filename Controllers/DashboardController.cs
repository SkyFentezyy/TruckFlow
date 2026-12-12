using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;
using TaskStatus = TruckFlow.Models.TaskStatus;

namespace TruckFlow.Controllers;

public class DashboardController(ApplicationDbContext db) : BaseController(db)
{
    public async Task<IActionResult> Index()
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();

        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var in30 = today.AddDays(30);
        var utcMonthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var utcMonthEnd = utcMonthStart.AddMonths(1);

        var vm = new DashboardViewModel
        {
            Clients = await Db.Clients.CountAsync(x => x.CompanyId == companyId),
            Orders = await Db.Orders.CountAsync(x => x.CompanyId == companyId),
            ActiveOrders = await Db.Orders.CountAsync(x => x.CompanyId == companyId &&
                (x.Status == OrderStatus.Planned || x.Status == OrderStatus.InTransit)),
            Drivers = await Db.Drivers.CountAsync(x => x.CompanyId == companyId && x.IsActive),
            Vehicles = await Db.Vehicles.CountAsync(x => x.CompanyId == companyId && x.IsActive),
            DeliveredThisMonth = await Db.Orders.CountAsync(x => x.CompanyId == companyId &&
                x.Status == OrderStatus.Delivered &&
                (x.DeliveredAt ?? x.LoadingDate) >= monthStart && (x.DeliveredAt ?? x.LoadingDate) < monthEnd),
            RevenueThisMonth = await Db.Orders.Where(x => x.CompanyId == companyId &&
                x.Status == OrderStatus.Delivered &&
                (x.DeliveredAt ?? x.LoadingDate) >= monthStart && (x.DeliveredAt ?? x.LoadingDate) < monthEnd)
                .SumAsync(x => (decimal?)x.Price) ?? 0m,
            ProfitThisMonth = await Db.TripCalculations.Where(x => x.CompanyId == companyId && x.CreatedAt >= utcMonthStart && x.CreatedAt < utcMonthEnd)
                .SumAsync(x => (decimal?)x.NetProfit) ?? 0m,
            RecentOrders = await Db.Orders.Include(x => x.Client).Include(x => x.Driver)
                .Where(x => x.CompanyId == companyId).OrderByDescending(x => x.CreatedAt).Take(6).ToListAsync(),
            RecentCalculations = await Db.TripCalculations.Where(x => x.CompanyId == companyId)
                .OrderByDescending(x => x.CreatedAt).Take(5).ToListAsync(),
            ExpiringDocuments = await Db.Documents.Include(x => x.Vehicle).Include(x => x.Driver)
                .Where(x => x.CompanyId == companyId && x.ValidTo != null && x.ValidTo >= today && x.ValidTo <= in30)
                .OrderBy(x => x.ValidTo).Take(6).ToListAsync(),
            ExpiredDocuments = await Db.Documents.CountAsync(x => x.CompanyId == companyId && x.ValidTo != null && x.ValidTo < today),
            UpcomingMaintenance = await Db.MaintenanceRecords.Include(x => x.Vehicle)
                .Where(x => x.CompanyId == companyId && x.NextServiceDate != null && x.NextServiceDate >= today && x.NextServiceDate <= in30)
                .OrderBy(x => x.NextServiceDate).Take(6).ToListAsync(),
            OverdueTasks = await Db.Tasks.Include(x => x.Driver)
                .Where(x => x.CompanyId == companyId && x.Status != TaskStatus.Done && x.DueDate < today)
                .OrderBy(x => x.DueDate).Take(6).ToListAsync(),
            DriversWithoutVehicle = await Db.Drivers.Where(x => x.CompanyId == companyId && x.IsActive && x.VehicleId == null)
                .OrderBy(x => x.FullName).Take(5).ToListAsync(),
            OrdersWithoutDriver = await Db.Orders.Include(x => x.Client)
                .Where(x => x.CompanyId == companyId && x.DriverId == null &&
                    (x.Status == OrderStatus.Planned || x.Status == OrderStatus.InTransit))
                .OrderBy(x => x.LoadingDate).Take(5).ToListAsync()
        };

        ViewData["Title"] = "Огляд";
        return View(vm);
    }
}
