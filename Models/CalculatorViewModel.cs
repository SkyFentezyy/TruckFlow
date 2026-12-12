using System.ComponentModel.DataAnnotations;

namespace TruckFlow.Models;

public class TripCalculatorInput
{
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
}

public class TripCalculationResult
{
    public decimal DriverGross { get; set; }
    public decimal DriverTax { get; set; }
    public decimal DriverNet { get; set; }
    public decimal FuelTrip { get; set; }
    public decimal FuelDelivery { get; set; }
    public decimal Fuel { get; set; }
    public decimal Amortization { get; set; }
    public decimal Additional { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal NetProfit { get; set; }
    public decimal ProfitAfterReserve { get; set; }
    public decimal RatePerKm { get; set; }
    public decimal ProfitPerKm { get; set; }
    public decimal ProfitabilityPercent { get; set; }
    public decimal MinimumRatePerKm { get; set; }
    public decimal BreakEvenFreight { get; set; }
    public string Status { get; set; } = "";
    public bool IsProfitable => NetProfit > 0;
}

public class TripCalculatorViewModel
{
    [Display(Name = "Вартість рейсу / фрахт, ₴")]
    [Range(0, 999999999, ErrorMessage = "Фрахт не може бути від'ємним")]
    public decimal Freight { get; set; }

    [Display(Name = "Кількість кілометрів")]
    [Range(0, 999999, ErrorMessage = "Кілометри не можуть бути від'ємними")]
    public decimal Distance { get; set; }

    [Display(Name = "Витрата пального на 100 км, л")]
    [Range(0, 9999, ErrorMessage = "Некоректна витрата пального")] public decimal FuelConsumption { get; set; }

    [Display(Name = "Ціна пального за літр, ₴")]
    [Range(0, 999999, ErrorMessage = "Некоректна ціна пального")] public decimal FuelPrice { get; set; }

    [Display(Name = "Кілометри подачі")]
    [Range(0, 999999, ErrorMessage = "Некоректна відстань подачі")] public decimal DeliveryDistance { get; set; }

    [Display(Name = "Витрата пального подачі на 100 км, л")]
    [Range(0, 9999, ErrorMessage = "Некоректна витрата пального на подачу")] public decimal DeliveryFuelConsumption { get; set; }

    [Display(Name = "Ціна пального подачі за літр, ₴")]
    [Range(0, 999999, ErrorMessage = "Некоректна ціна пального на подачу")] public decimal DeliveryFuelPrice { get; set; }

    [Display(Name = "Амортизація, % від фрахту")]
    [Range(0, 100, ErrorMessage = "Відсоток має бути від 0 до 100")] public decimal AmortizationPercent { get; set; }

    [Display(Name = "Зарплата логіста, ₴")]
    [Range(0, 999999999, ErrorMessage = "Некоректна зарплата логіста")] public decimal LogisticSalary { get; set; }

    [Display(Name = "Водію від рейсу, %")]
    [Range(0, 100, ErrorMessage = "Відсоток водія має бути від 0 до 100")] public decimal DriverPercent { get; set; }

    [Display(Name = "Утримання / податок водія, ₴")]
    [Range(0, 999999999, ErrorMessage = "Некоректний податок")] public decimal DriverTax { get; set; }

    [Display(Name = "Платні дороги, ₴")]
    [Range(0, 999999999, ErrorMessage = "Некоректна сума")] public decimal TollRoads { get; set; }

    [Display(Name = "Завантаження / розвантаження, ₴")]
    [Range(0, 999999999, ErrorMessage = "Некоректна сума")] public decimal LoadingUnloading { get; set; }

    [Display(Name = "Документи / митниця / T1, ₴")]
    [Range(0, 999999999, ErrorMessage = "Некоректна сума")] public decimal DocumentsCustoms { get; set; }

    [Display(Name = "Простій, ₴")]
    [Range(0, 999999999, ErrorMessage = "Некоректна сума")] public decimal Downtime { get; set; }

    [Display(Name = "Інші витрати, ₴")]
    [Range(0, 999999999, ErrorMessage = "Некоректна сума")] public decimal OtherExpenses { get; set; }

    [Display(Name = "Маршрут")]
    [MaxLength(180)] public string Route { get; set; } = "";

    [Display(Name = "Водій")]
    [MaxLength(160)] public string DriverName { get; set; } = "";

    [Display(Name = "Телефон")]
    [MaxLength(40)] public string Phone { get; set; } = "";

    [Display(Name = "Коментар")]
    [MaxLength(1000)] public string Comment { get; set; } = "";

    [Display(Name = "Замовлення")]
    public Guid? OrderId { get; set; }

    [Display(Name = "Клієнт")]
    public Guid? ClientId { get; set; }

    [Display(Name = "Водій")]
    public Guid? DriverId { get; set; }

    public TripCalculationResult? Result { get; set; }
    public List<TripCalculation> History { get; set; } = new();
    public List<Client> Clients { get; set; } = new();
    public List<TransportOrder> Orders { get; set; } = new();
    public List<Driver> Drivers { get; set; } = new();

    public TripCalculatorInput ToInput() => new()
    {
        Freight = Freight,
        Distance = Distance,
        FuelConsumption = FuelConsumption,
        FuelPrice = FuelPrice,
        DeliveryDistance = DeliveryDistance,
        DeliveryFuelConsumption = DeliveryFuelConsumption,
        DeliveryFuelPrice = DeliveryFuelPrice,
        AmortizationPercent = AmortizationPercent,
        LogisticSalary = LogisticSalary,
        DriverPercent = DriverPercent,
        DriverTax = DriverTax,
        TollRoads = TollRoads,
        LoadingUnloading = LoadingUnloading,
        DocumentsCustoms = DocumentsCustoms,
        Downtime = Downtime,
        OtherExpenses = OtherExpenses
    };
}
