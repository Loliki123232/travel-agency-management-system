using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TravelAgencyManagementSystem.Data.Migrations;

/// <inheritdoc />
public partial class _20261208222552_AddTransportRouteDistance : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<double>(
            name: "RouteDistanceKm",
            table: "Transports",
            type: "double precision",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "RouteDistanceKm",
            table: "Transports");
    }
}
