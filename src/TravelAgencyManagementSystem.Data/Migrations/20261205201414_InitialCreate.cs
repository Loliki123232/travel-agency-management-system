using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TravelAgencyManagementSystem.Data.Migrations;

/// <inheritdoc />
public partial class _20261205201414_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Customers",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                PasswordHash = table.Column<string>(type: "text", nullable: false),
                FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                MiddleName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                PassportNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                IsAdmin = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Customers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Hotels",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Category = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                BasePricePerNight = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Hotels", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Transports",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                DepartureCity = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                ArrivalCity = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                DepartureDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ArrivalDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                PricePerKilometer = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Transports", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "PaymentMethods",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CustomerId = table.Column<int>(type: "integer", nullable: false),
                CardHolder = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                MaskedCardNumber = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                ExpiryDate = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PaymentMethods", x => x.Id);
                table.ForeignKey(
                    name: "FK_PaymentMethods_Customers_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Customers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "HotelServices",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                HotelId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                Category = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                Price = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_HotelServices", x => x.Id);
                table.ForeignKey(
                    name: "FK_HotelServices_Hotels_HotelId",
                    column: x => x.HotelId,
                    principalTable: "Hotels",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Trips",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CustomerId = table.Column<int>(type: "integer", nullable: false),
                HotelId = table.Column<Guid>(type: "uuid", nullable: false),
                TransportId = table.Column<Guid>(type: "uuid", nullable: false),
                TransportType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                FromCity = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                ToCity = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                TransportPrice = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                HotelPrice = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                TotalPrice = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                DepartureDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Nights = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Trips", x => x.Id);
                table.ForeignKey(
                    name: "FK_Trips_Customers_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Customers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Trips_Hotels_HotelId",
                    column: x => x.HotelId,
                    principalTable: "Hotels",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Trips_Transports_TransportId",
                    column: x => x.TransportId,
                    principalTable: "Transports",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "TripHotelServices",
            columns: table => new
            {
                TripId = table.Column<Guid>(type: "uuid", nullable: false),
                HotelServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                PriceAtBooking = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TripHotelServices", x => new { x.TripId, x.HotelServiceId });
                table.ForeignKey(
                    name: "FK_TripHotelServices_HotelServices_HotelServiceId",
                    column: x => x.HotelServiceId,
                    principalTable: "HotelServices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_TripHotelServices_Trips_TripId",
                    column: x => x.TripId,
                    principalTable: "Trips",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Customers_Email",
            table: "Customers",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_HotelServices_HotelId",
            table: "HotelServices",
            column: "HotelId");

        migrationBuilder.CreateIndex(
            name: "IX_PaymentMethods_CustomerId",
            table: "PaymentMethods",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_TripHotelServices_HotelServiceId",
            table: "TripHotelServices",
            column: "HotelServiceId");

        migrationBuilder.CreateIndex(
            name: "IX_Trips_CustomerId",
            table: "Trips",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_Trips_HotelId",
            table: "Trips",
            column: "HotelId");

        migrationBuilder.CreateIndex(
            name: "IX_Trips_TransportId",
            table: "Trips",
            column: "TransportId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PaymentMethods");

        migrationBuilder.DropTable(
            name: "TripHotelServices");

        migrationBuilder.DropTable(
            name: "HotelServices");

        migrationBuilder.DropTable(
            name: "Trips");

        migrationBuilder.DropTable(
            name: "Customers");

        migrationBuilder.DropTable(
            name: "Hotels");

        migrationBuilder.DropTable(
            name: "Transports");
    }
}
