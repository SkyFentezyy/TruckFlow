using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using TruckFlow.Services;

namespace TruckFlow.Models;

public static class AppRoles
{
    public const string Admin = "Адміністратор";
    public const string Dispatcher = "Диспетчер";
    public const string Driver = "Водій";
    public const string AdminOrDispatcher = Admin + "," + Dispatcher;
}

public class ApplicationUser : IdentityUser
{
    [MaxLength(120)] public string FullName { get; set; } = "";
    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Company
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [Required(ErrorMessage = "Вкажіть назву компанії"), MaxLength(180)] public string Name { get; set; } = "";
    [MaxLength(300)] public string? LogoPath { get; set; }
    [MaxLength(40)] public string Phone { get; set; } = "";
    [MaxLength(160)] public string Email { get; set; } = "";
    [MaxLength(220)] public string Address { get; set; } = "";
    public bool IsConfigured { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public decimal DefaultFuelConsumption { get; set; } = 36m;
    public decimal DefaultFuelPrice { get; set; } = 91m;
    public decimal DefaultDriverPercent { get; set; } = 15m;
    public decimal DefaultAmortizationPercent { get; set; } = 10m;
    public decimal DefaultDriverTax { get; set; } = 400m;
    [MaxLength(10)] public string Currency { get; set; } = "грн";
}

public class Client
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    [Required(ErrorMessage = "Вкажіть назву клієнта"), MaxLength(180)] public string Name { get; set; } = "";
    [MaxLength(120)] public string ContactPerson { get; set; } = "";
    [MaxLength(40)] public string Phone { get; set; } = "";
    [MaxLength(160), OptionalEmailAddress] public string Email { get; set; } = "";
    [MaxLength(220)] public string Address { get; set; } = "";
    [MaxLength(40)] public string TaxId { get; set; } = "";
    public string Notes { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Driver
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }
    public Guid? VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }
    [Required(ErrorMessage = "Вкажіть ПІБ водія"), MaxLength(160)] public string FullName { get; set; } = "";
    [MaxLength(160), OptionalEmailAddress] public string? Email { get; set; }
    [MaxLength(40)] public string? Phone { get; set; }
    [MaxLength(100)] public string? PassportNumber { get; set; }
    [MaxLength(100)] public string? ForeignPassportNumber { get; set; }
    [Required(ErrorMessage = "Вкажіть номер посвідчення"), MaxLength(60)] public string LicenseNumber { get; set; } = "";
    public DateTime? LicenseExpiry { get; set; }
    public bool IsActive { get; set; } = true;
    public string Notes { get; set; } = "";
}

public class Vehicle
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    [Required(ErrorMessage = "Вкажіть державний номер"), MaxLength(20)] public string RegistrationNumber { get; set; } = "";
    [Required(ErrorMessage = "Вкажіть марку та модель"), MaxLength(80)] public string MakeModel { get; set; } = "";
    [MaxLength(40)] public string Type { get; set; } = "";
    [Required(ErrorMessage = "Вкажіть рік випуску")]
    public int Year { get; set; }
    [Required(ErrorMessage = "Вкажіть пробіг")]
    public decimal Mileage { get; set; }
    public bool IsActive { get; set; } = true;
    public string Notes { get; set; } = "";
}

public enum OrderStatus { Draft, Planned, InTransit, Delivered, Cancelled }

public class TransportOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid? ClientId { get; set; }
    public Client? Client { get; set; }
    [Required(ErrorMessage = "Вкажіть номер замовлення"), MaxLength(40)] public string OrderNumber { get; set; } = "";
    [Required(ErrorMessage = "Вкажіть вантаж"), MaxLength(160)] public string Cargo { get; set; } = "";
    [Required(ErrorMessage = "Вкажіть пункт завантаження"), MaxLength(180)] public string Origin { get; set; } = "";
    [Required(ErrorMessage = "Вкажіть пункт доставки"), MaxLength(180)] public string Destination { get; set; } = "";
    public DateTime LoadingDate { get; set; } = DateTime.Today;
    public DateTime? DeliveryDate { get; set; }
    public decimal Distance { get; set; }
    public decimal Price { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Draft;
    public Guid? DriverId { get; set; }
    public Driver? Driver { get; set; }
    public Guid? VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }
    public string Notes { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeliveredAt { get; set; }
    public ICollection<OrderStatusChange> StatusHistory { get; set; } = new List<OrderStatusChange>();
}

public class OrderStatusChange
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid OrderId { get; set; }
    public TransportOrder? Order { get; set; }
    public OrderStatus Status { get; set; }
    [MaxLength(300)] public string Note { get; set; } = "";
    [MaxLength(160)] public string ChangedBy { get; set; } = "";
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}

public class MaintenanceRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    [Required(ErrorMessage = "Оберіть автомобіль")]
    public Guid VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }
    [Required(ErrorMessage = "Опишіть роботи з техобслуговування"), MaxLength(180)] public string Description { get; set; } = "";
    [Required(ErrorMessage = "Вкажіть дату обслуговування")]
    public DateTime ServiceDate { get; set; } = DateTime.Today;
    [Required(ErrorMessage = "Вкажіть вартість")]
    public decimal Cost { get; set; }
    [Required(ErrorMessage = "Вкажіть пробіг")]
    public decimal Mileage { get; set; }
    public DateTime? NextServiceDate { get; set; }
    public string Notes { get; set; } = "";
}

public class StoredDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid? VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }
    public Guid? DriverId { get; set; }
    public Driver? Driver { get; set; }
    [Required(ErrorMessage = "Вкажіть назву документа"), MaxLength(180)] public string Name { get; set; } = "";
    [MaxLength(80)] public string Category { get; set; } = "";
    [MaxLength(100)] public string DocumentType { get; set; } = "";
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    [MaxLength(300)] public string FilePath { get; set; } = "";
    [MaxLength(120)] public string ContentType { get; set; } = "application/octet-stream";
    public long Size { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}

public enum TaskStatus { Open, InProgress, Done }
public enum TaskPriority { Low, Normal, High }

public class TripTask
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid? OrderId { get; set; }
    public TransportOrder? Order { get; set; }
    public Guid? DriverId { get; set; }
    public Driver? Driver { get; set; }
    [Required(ErrorMessage = "Вкажіть назву завдання"), MaxLength(180)] public string Title { get; set; } = "";
    public string Details { get; set; } = "";
    [Required(ErrorMessage = "Вкажіть термін виконання")]
    public DateTime DueDate { get; set; } = DateTime.Today;
    [Required(ErrorMessage = "Оберіть статус")]
    public TaskStatus Status { get; set; } = TaskStatus.Open;
    [Required(ErrorMessage = "Оберіть пріоритет")]
    public TaskPriority Priority { get; set; } = TaskPriority.Normal;
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class TripCalculation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid? OrderId { get; set; }
    public TransportOrder? Order { get; set; }
    public Guid? ClientId { get; set; }
    public Client? Client { get; set; }
    public Guid? DriverId { get; set; }
    public Driver? Driver { get; set; }
    [MaxLength(180)] public string Route { get; set; } = "";
    [MaxLength(160)] public string DriverName { get; set; } = "";
    [MaxLength(40)] public string Phone { get; set; } = "";
    public string Comment { get; set; } = "";
    public decimal Freight { get; set; }
    public decimal Distance { get; set; }
    public decimal FuelConsumption { get; set; }
    public decimal FuelPrice { get; set; }
    public decimal DeliveryDistance { get; set; }
    public decimal DeliveryFuelConsumption { get; set; }
    public decimal DeliveryFuelPrice { get; set; }
    public decimal AmortizationPercent { get; set; }
    public decimal LogisticSalary { get; set; }
    public decimal DriverPercent { get; set; }
    public decimal DriverTax { get; set; }
    public decimal TollRoads { get; set; }
    public decimal LoadingUnloading { get; set; }
    public decimal DocumentsCustoms { get; set; }
    public decimal Downtime { get; set; }
    public decimal OtherExpenses { get; set; }
    public decimal DriverGross { get; set; }
    public decimal DriverNet { get; set; }
    public decimal Fuel { get; set; }
    public decimal Amortization { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal NetProfit { get; set; }
    public decimal ProfitAfterReserve { get; set; }
    public decimal RatePerKm { get; set; }
    public decimal ProfitPerKm { get; set; }
    public decimal ProfitabilityPercent { get; set; }
    public decimal MinimumRatePerKm { get; set; }
    [MaxLength(40)] public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
