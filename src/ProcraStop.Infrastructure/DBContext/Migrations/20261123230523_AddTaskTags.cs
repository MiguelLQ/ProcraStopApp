using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProcraStop.Infrastructure.DBContext.Migrations;

/// <inheritdoc />
public partial class _20261123230523_AddTaskTags : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "TagsText",
            table: "Tasks",
            type: "TEXT",
            maxLength: 300,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "TagsText",
            table: "Tasks");
    }
}
