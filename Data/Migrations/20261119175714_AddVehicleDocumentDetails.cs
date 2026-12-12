using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TruckFlow.Data.Migrations
{
    public partial class AddVehicleDocumentDetails : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DocumentType",
                table: "Documents",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "ValidFrom",
                table: "Documents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ValidTo",
                table: "Documents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VehicleId",
                table: "Documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Documents_VehicleId",
                table: "Documents",
                column: "VehicleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Vehicles_VehicleId",
                table: "Documents",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Vehicles_VehicleId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_VehicleId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "DocumentType",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "ValidFrom",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "ValidTo",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "VehicleId",
                table: "Documents");
        }
    }
}
