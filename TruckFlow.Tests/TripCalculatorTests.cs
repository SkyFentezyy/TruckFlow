using TruckFlow.Models;
using TruckFlow.Services;
using Xunit;

namespace TruckFlow.Tests;

public class TripCalculatorTests
{
    private static TripCalculatorInput AcceptanceInput() => new()
    {
        Freight = 140_000m,
        Distance = 1_500m,
        FuelConsumption = 36m,
        FuelPrice = 91m,
        AmortizationPercent = 10m,
        DriverPercent = 15m,
        DriverTax = 400m
    };

    [Fact]
    public void Acceptance_example_matches_customer_table()
    {
        var result = TripCalculator.Calculate(AcceptanceInput());

        Assert.Equal(21_000m, result.DriverGross);
        Assert.Equal(20_600m, result.DriverNet);
        Assert.Equal(49_140m, result.Fuel);
        Assert.Equal(70_140m, result.TotalExpenses);
        Assert.Equal(69_860m, result.NetProfit);
        Assert.Equal(14_000m, result.Amortization);
        Assert.Equal(55_860m, result.ProfitAfterReserve);
        Assert.Equal(93.33m, Math.Round(result.RatePerKm, 2));
        Assert.Equal(46.57m, Math.Round(result.ProfitPerKm, 2));
        Assert.Equal(49.9m, Math.Round(result.ProfitabilityPercent, 1));
        Assert.Equal(46.76m, Math.Round(result.MinimumRatePerKm, 2));
        Assert.Equal("Вигідний рейс", result.Status);
    }

    [Fact]
    public void Delivery_leg_adds_its_own_fuel()
    {
        var input = AcceptanceInput();
        input.DeliveryDistance = 100m;
        input.DeliveryFuelConsumption = 30m;
        input.DeliveryFuelPrice = 90m;

        var result = TripCalculator.Calculate(input);

        Assert.Equal(2_700m, result.FuelDelivery);
        Assert.Equal(51_840m, result.Fuel);
        Assert.Equal(72_840m, result.TotalExpenses);
    }

    [Fact]
    public void Additional_expenses_are_included_in_total()
    {
        var input = AcceptanceInput();
        input.LogisticSalary = 2_000m;
        input.TollRoads = 1_000m;
        input.LoadingUnloading = 1_500m;
        input.DocumentsCustoms = 800m;
        input.Downtime = 500m;
        input.OtherExpenses = 200m;

        var result = TripCalculator.Calculate(input);

        Assert.Equal(6_000m, result.Additional);
        Assert.Equal(76_140m, result.TotalExpenses);
        Assert.Equal(63_860m, result.NetProfit);
    }

    [Fact]
    public void Driver_net_never_goes_below_zero()
    {
        var input = AcceptanceInput();
        input.DriverTax = 30_000m;

        var result = TripCalculator.Calculate(input);

        Assert.Equal(21_000m, result.DriverGross);
        Assert.Equal(0m, result.DriverNet);
    }

    [Fact]
    public void Loss_making_trip_is_reported()
    {
        var input = AcceptanceInput();
        input.Freight = 1_000m;
        input.Distance = 100m;

        var result = TripCalculator.Calculate(input);

        Assert.True(result.NetProfit < 0);
        Assert.Equal("Збитковий рейс", result.Status);
        Assert.False(result.IsProfitable);
    }

    [Fact]
    public void Empty_freight_returns_prompt_instead_of_division_by_zero()
    {
        var input = AcceptanceInput();
        input.Freight = 0m;

        var result = TripCalculator.Calculate(input);

        Assert.Equal(0m, result.ProfitabilityPercent);
        Assert.Equal("Заповніть фрахт", result.Status);
    }

    [Fact]
    public void Zero_distance_does_not_divide_by_zero()
    {
        var input = AcceptanceInput();
        input.Distance = 0m;

        var result = TripCalculator.Calculate(input);

        Assert.Equal(0m, result.RatePerKm);
        Assert.Equal(0m, result.ProfitPerKm);
        Assert.Equal(0m, result.MinimumRatePerKm);
    }

    [Fact]
    public void Break_even_freight_covers_costs()
    {
        var input = AcceptanceInput();
        var result = TripCalculator.Calculate(input);

        var atBreakEven = input;
        atBreakEven.Freight = result.BreakEvenFreight;
        var check = TripCalculator.Calculate(atBreakEven);

        Assert.InRange(check.NetProfit, -0.01m, 0.01m);
    }
}
