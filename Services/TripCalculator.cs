namespace TruckFlow.Services;

using TruckFlow.Models;

public static class TripCalculator
{
    public static TripCalculationResult Calculate(TripCalculatorInput i)
    {
        var driverGross = i.Freight * i.DriverPercent / 100m;
        var driverNet = Math.Max(0m, driverGross - i.DriverTax);
        var fuelTrip = i.Distance * i.FuelConsumption / 100m * i.FuelPrice;
        var fuelDelivery = i.DeliveryDistance * i.DeliveryFuelConsumption / 100m * i.DeliveryFuelPrice;
        var fuel = fuelTrip + fuelDelivery;
        var amortization = i.Freight * i.AmortizationPercent / 100m;
        var additional = i.LogisticSalary + i.TollRoads + i.LoadingUnloading + i.DocumentsCustoms + i.Downtime + i.OtherExpenses;
        var total = driverNet + i.DriverTax + fuel + additional;
        var profit = i.Freight - total;
        var breakEven = i.DriverPercent < 100m
            ? (fuel + additional) / (1m - i.DriverPercent / 100m)
            : 0m;

        return new TripCalculationResult
        {
            DriverGross = driverGross,
            DriverTax = i.DriverTax,
            DriverNet = driverNet,
            FuelTrip = fuelTrip,
            FuelDelivery = fuelDelivery,
            Fuel = fuel,
            Amortization = amortization,
            Additional = additional,
            TotalExpenses = total,
            NetProfit = profit,
            ProfitAfterReserve = profit - amortization,
            RatePerKm = i.Distance > 0 ? i.Freight / i.Distance : 0m,
            ProfitPerKm = i.Distance > 0 ? profit / i.Distance : 0m,
            ProfitabilityPercent = i.Freight > 0 ? profit / i.Freight * 100m : 0m,
            MinimumRatePerKm = i.Distance > 0 ? total / i.Distance : 0m,
            BreakEvenFreight = breakEven,
            Status = i.Freight <= 0
                ? "Заповніть фрахт"
                : profit > 0 ? "Вигідний рейс" : profit < 0 ? "Збитковий рейс" : "Без прибутку"
        };
    }
}
