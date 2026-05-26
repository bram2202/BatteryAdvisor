using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BatteryAdvisor.Core.Migrations
{
    /// <inheritdoc />
    public partial class AddEnergyHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EnergyHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    EntityId = table.Column<string>(type: "TEXT", nullable: false),
                    EntityType = table.Column<int>(type: "INTEGER", nullable: false),
                    Year = table.Column<int>(type: "INTEGER", nullable: false),
                    Month = table.Column<int>(type: "INTEGER", nullable: false),
                    AverageValue = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnergyHistory", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EnergyHistory_EntityId_EntityType_Year_Month",
                table: "EnergyHistory",
                columns: new[] { "EntityId", "EntityType", "Year", "Month" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EnergyHistory");
        }
    }
}
