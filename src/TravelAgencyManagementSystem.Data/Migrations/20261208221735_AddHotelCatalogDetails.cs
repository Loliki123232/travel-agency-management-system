using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TravelAgencyManagementSystem.Data.Migrations;

/// <inheritdoc />
public partial class _20261208221735_AddHotelCatalogDetails : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Address",
            table: "Hotels",
            type: "character varying(250)",
            maxLength: 250,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "City",
            table: "Hotels",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Description",
            table: "Hotels",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: true);
        migrationBuilder.Sql("""
            UPDATE "Hotels" AS hotel SET "City" = seed.city
            FROM (VALUES
                ('Grand Moscow Hotel', 'Москва'),
                ('Nevsky Palace', 'Санкт-Петербург'),
                ('Kazan Riviera', 'Казань'),
                ('Sochi Sea Resort', 'Сочи'),
                ('Baikal Comfort', 'Иркутск'),
                ('Golden Ring Inn', 'Владимир')
            ) AS seed(name, city)
            WHERE hotel."Name" = seed.name AND hotel."City" IS NULL;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Address",
            table: "Hotels");

        migrationBuilder.DropColumn(
            name: "City",
            table: "Hotels");

        migrationBuilder.DropColumn(
            name: "Description",
            table: "Hotels");
    }
}
