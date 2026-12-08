using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TravelAgencyManagementSystem.Data.Migrations;

/// <inheritdoc />
public partial class _20261208221312_AddPasswordRecovery : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "PasswordResetAttempts",
            table: "Customers",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "PasswordResetExpiresUtc",
            table: "Customers",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PasswordResetHash",
            table: "Customers",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "PasswordResetRequestedUtc",
            table: "Customers",
            type: "timestamp with time zone",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "PasswordResetAttempts",
            table: "Customers");

        migrationBuilder.DropColumn(
            name: "PasswordResetExpiresUtc",
            table: "Customers");

        migrationBuilder.DropColumn(
            name: "PasswordResetHash",
            table: "Customers");

        migrationBuilder.DropColumn(
            name: "PasswordResetRequestedUtc",
            table: "Customers");
    }
}
