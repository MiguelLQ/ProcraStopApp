using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProcraStop.Infrastructure.DBContext.Migrations;

/// <inheritdoc />
public partial class _20261127015611_AddMotivationAndRewards : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ProgressEvents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Source = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                SourceKey = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Kind = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                Points = table.Column<int>(type: "INTEGER", nullable: false),
                OccurredAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProgressEvents", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "RewardRedemptions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                RewardId = table.Column<Guid>(type: "TEXT", nullable: false),
                RewardName = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                Cost = table.Column<int>(type: "INTEGER", nullable: false),
                RedeemedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RewardRedemptions", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Rewards",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                Cost = table.Column<int>(type: "INTEGER", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Rewards", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ProgressEvents_OccurredAtUtc",
            table: "ProgressEvents",
            column: "OccurredAtUtc");

        migrationBuilder.CreateIndex(
            name: "IX_ProgressEvents_Source_SourceKey_Kind",
            table: "ProgressEvents",
            columns: new[] { "Source", "SourceKey", "Kind" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RewardRedemptions_RedeemedAtUtc",
            table: "RewardRedemptions",
            column: "RedeemedAtUtc");

        migrationBuilder.CreateIndex(
            name: "IX_Rewards_IsActive_Cost",
            table: "Rewards",
            columns: new[] { "IsActive", "Cost" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ProgressEvents");

        migrationBuilder.DropTable(
            name: "RewardRedemptions");

        migrationBuilder.DropTable(
            name: "Rewards");
    }
}
