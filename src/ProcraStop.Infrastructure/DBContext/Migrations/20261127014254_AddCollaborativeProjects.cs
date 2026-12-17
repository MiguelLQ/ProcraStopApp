using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProcraStop.Infrastructure.DBContext.Migrations;

/// <inheritdoc />
public partial class _20261127014254_AddCollaborativeProjects : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CollaborativeProjects",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                Objective = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                DueDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                IsArchived = table.Column<bool>(type: "INTEGER", nullable: false),
                ParticipantsJson = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "[]"),
                AssignmentsJson = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "[]")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CollaborativeProjects", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CollaborativeProjects_IsArchived_DueDate",
            table: "CollaborativeProjects",
            columns: new[] { "IsArchived", "DueDate" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CollaborativeProjects");
    }
}
