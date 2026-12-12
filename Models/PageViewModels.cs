namespace TruckFlow.Models;

public class OrdersIndexViewModel
{
    public PagedResult<TransportOrder> Orders { get; set; } = new();
    public string? Search { get; set; }
    public OrderStatus? Status { get; set; }
    public Guid? ClientId { get; set; }
    public List<Client> Clients { get; set; } = new();
    public int TotalAll { get; set; }
    public int ActiveCount { get; set; }
    public int DeliveredCount { get; set; }
    public decimal DeliveredRevenue { get; set; }
}

public class OrderDetailsViewModel
{
    public TransportOrder Order { get; set; } = new();
    public List<OrderStatusChange> History { get; set; } = new();
    public List<TripCalculation> Calculations { get; set; } = new();
    public List<TripTask> Tasks { get; set; } = new();
    public List<Driver> Drivers { get; set; } = new();
    public List<Vehicle> Vehicles { get; set; } = new();
}

public class DashboardViewModel
{
    public int Clients { get; set; }
    public int Orders { get; set; }
    public int ActiveOrders { get; set; }
    public int Drivers { get; set; }
    public int Vehicles { get; set; }
    public int DeliveredThisMonth { get; set; }
    public decimal RevenueThisMonth { get; set; }
    public decimal ProfitThisMonth { get; set; }
    public List<TransportOrder> RecentOrders { get; set; } = new();
    public List<TripCalculation> RecentCalculations { get; set; } = new();
    public List<StoredDocument> ExpiringDocuments { get; set; } = new();
    public List<MaintenanceRecord> UpcomingMaintenance { get; set; } = new();
    public List<TripTask> OverdueTasks { get; set; } = new();
    public List<Driver> DriversWithoutVehicle { get; set; } = new();
    public List<TransportOrder> OrdersWithoutDriver { get; set; } = new();
    public int ExpiredDocuments { get; set; }
}

public class ReportsViewModel
{
    public DateTime From { get; set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    public DateTime To { get; set; } = DateTime.Today;
    public int OrdersTotal { get; set; }
    public int OrdersDelivered { get; set; }
    public decimal DeliveredRevenue { get; set; }
    public int CalculationsCount { get; set; }
    public decimal CalculationFreight { get; set; }
    public decimal CalculationExpenses { get; set; }
    public decimal CalculationProfit { get; set; }
    public decimal ProfitabilityPercent => CalculationFreight > 0 ? CalculationProfit / CalculationFreight * 100m : 0m;
    public List<TransportOrder> DeliveredOrders { get; set; } = new();
    public List<TripCalculation> Calculations { get; set; } = new();
    public List<GroupRow> ByClient { get; set; } = new();
    public List<GroupRow> ByDriver { get; set; } = new();
    public List<GroupRow> ByRoute { get; set; } = new();
}

public class GroupRow
{
    public string Name { get; set; } = "";
    public int Count { get; set; }
    public decimal Revenue { get; set; }
    public decimal Profit { get; set; }
    public decimal Profitability => Revenue > 0 ? Profit / Revenue * 100m : 0m;
}

public class ClientDetailsViewModel
{
    public Client Client { get; set; } = new();
    public List<TransportOrder> Orders { get; set; } = new();
    public decimal Revenue { get; set; }
    public decimal Profit { get; set; }
}

public class DriverDetailsViewModel
{
    public Driver Driver { get; set; } = new();
    public List<TransportOrder> Orders { get; set; } = new();
    public List<TripTask> Tasks { get; set; } = new();
    public List<StoredDocument> Documents { get; set; } = new();
}

public class VehicleDetailsViewModel
{
    public Vehicle Vehicle { get; set; } = new();
    public List<TransportOrder> Orders { get; set; } = new();
    public List<MaintenanceRecord> Maintenance { get; set; } = new();
    public List<StoredDocument> Documents { get; set; } = new();
}

public class SearchViewModel
{
    public string Query { get; set; } = "";
    public List<Client> Clients { get; set; } = new();
    public List<TransportOrder> Orders { get; set; } = new();
    public List<Driver> Drivers { get; set; } = new();
    public List<Vehicle> Vehicles { get; set; } = new();
    public List<StoredDocument> Documents { get; set; } = new();
    public List<TripTask> Tasks { get; set; } = new();
    public int Total => Clients.Count + Orders.Count + Drivers.Count + Vehicles.Count + Documents.Count + Tasks.Count;
}

public class SettingsViewModel
{
    public Company Company { get; set; } = new();
    public List<ApplicationUser> Users { get; set; } = new();
    public Dictionary<string, string> UserRoles { get; set; } = new();
    public int ActiveSessions { get; set; }
}

public class UserRowInput
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Вкажіть email"), System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessage = "Некоректна email-адреса")]
    public string Email { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Вкажіть ім'я користувача")] public string FullName { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Оберіть роль")] public string Role { get; set; } = AppRoles.Dispatcher;
    [System.ComponentModel.DataAnnotations.MinLength(6, ErrorMessage = "Мінімум 6 символів")] public string? Password { get; set; }
    public bool IsActive { get; set; } = true;
}
