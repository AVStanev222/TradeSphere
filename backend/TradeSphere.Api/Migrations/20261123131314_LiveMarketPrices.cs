using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeSphere.Api.Migrations
{
    /// <inheritdoc />
    public partial class LiveMarketPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PriceSource",
                table: "Assets",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Manual");

            migrationBuilder.Sql("UPDATE [Assets] SET [Description] = N'A decentralized digital currency on the Bitcoin network.' WHERE [Symbol] = N'BTC' AND [Description] = N'A decentralized digital currency, simulated here with a fixed seed price.'");

            migrationBuilder.AddColumn<DateTime>(
                name: "PriceUpdatedAt",
                table: "Assets",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PriceSource",
                table: "Assets");

            migrationBuilder.DropColumn(
                name: "PriceUpdatedAt",
                table: "Assets");
        }
    }
}
