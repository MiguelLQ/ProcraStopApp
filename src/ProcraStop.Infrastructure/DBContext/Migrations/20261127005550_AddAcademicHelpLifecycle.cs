using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProcraStop.Infrastructure.DBContext.Migrations;

/// <inheritdoc />
public partial class _20261127005550_AddAcademicHelpLifecycle : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "HistoryJson",
            table: "AcademicHelpRequests",
            type: "TEXT",
            nullable: false,
            defaultValue: "[]");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "HistoryJson",
            table: "AcademicHelpRequests");
    }
}
