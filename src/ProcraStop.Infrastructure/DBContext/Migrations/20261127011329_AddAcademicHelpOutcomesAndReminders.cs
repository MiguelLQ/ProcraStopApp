using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProcraStop.Infrastructure.DBContext.Migrations;

/// <inheritdoc />
public partial class _20261127011329_AddAcademicHelpOutcomesAndReminders : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Notes",
            table: "AcademicHelpRequests",
            type: "TEXT",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ReminderAtUtc",
            table: "AcademicHelpRequests",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ResourceUsed",
            table: "AcademicHelpRequests",
            type: "TEXT",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Response",
            table: "AcademicHelpRequests",
            type: "TEXT",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Solution",
            table: "AcademicHelpRequests",
            type: "TEXT",
            maxLength: 2000,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Notes",
            table: "AcademicHelpRequests");

        migrationBuilder.DropColumn(
            name: "ReminderAtUtc",
            table: "AcademicHelpRequests");

        migrationBuilder.DropColumn(
            name: "ResourceUsed",
            table: "AcademicHelpRequests");

        migrationBuilder.DropColumn(
            name: "Response",
            table: "AcademicHelpRequests");

        migrationBuilder.DropColumn(
            name: "Solution",
            table: "AcademicHelpRequests");
    }
}
