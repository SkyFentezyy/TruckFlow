using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TruckFlow.Data.Migrations
{
    public partial class AddTripCalculationHistory : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TripCalculations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Route = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Driver = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Comment = table.Column<string>(type: "text", nullable: false),
                    Freight = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Distance = table.Column<decimal>(type: "numeric", nullable: false),
                    FuelConsumption = table.Column<decimal>(type: "numeric", nullable: false),
                    FuelPrice = table.Column<decimal>(type: "numeric", nullable: false),
                    DeliveryDistance = table.Column<decimal>(type: "numeric", nullable: false),
                    DeliveryFuelConsumption = table.Column<decimal>(type: "numeric", nullable: false),
                    DeliveryFuelPrice = table.Column<decimal>(type: "numeric", nullable: false),
                    AmortizationPercent = table.Column<decimal>(type: "numeric", nullable: false),
                    LogisticSalary = table.Column<decimal>(type: "numeric", nullable: false),
                    DriverPercent = table.Column<decimal>(type: "numeric", nullable: false),
                    DriverTax = table.Column<decimal>(type: "numeric", nullable: false),
                    TollRoads = table.Column<decimal>(type: "numeric", nullable: false),
                    LoadingUnloading = table.Column<decimal>(type: "numeric", nullable: false),
                    DocumentsCustoms = table.Column<decimal>(type: "numeric", nullable: false),
                    Downtime = table.Column<decimal>(type: "numeric", nullable: false),
                    OtherExpenses = table.Column<decimal>(type: "numeric", nullable: false),
                    DriverGross = table.Column<decimal>(type: "numeric", nullable: false),
                    DriverNet = table.Column<decimal>(type: "numeric", nullable: false),
                    Fuel = table.Column<decimal>(type: "numeric", nullable: false),
                    Amortization = table.Column<decimal>(type: "numeric", nullable: false),
                    TotalExpenses = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    NetProfit = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    RatePerKm = table.Column<decimal>(type: "numeric", nullable: false),
                    ProfitPerKm = table.Column<decimal>(type: "numeric", nullable: false),
                    ProfitabilityPercent = table.Column<decimal>(type: "numeric", nullable: false),
                    MinimumRatePerKm = table.Column<decimal>(type: "numeric", nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TripCalculations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TripCalculations_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TripCalculations_CompanyId_CreatedAt",
                table: "TripCalculations",
                columns: new[] { "CompanyId", "CreatedAt" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TripCalculations");
        }
    }
}
