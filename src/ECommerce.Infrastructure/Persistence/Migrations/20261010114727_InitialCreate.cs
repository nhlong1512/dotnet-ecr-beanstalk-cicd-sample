using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ECommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ImageUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                    table.CheckConstraint("CK_Products_Name_NotBlank", "LEN(LTRIM(RTRIM([Name]))) > 0");
                    table.CheckConstraint("CK_Products_Price_NonNegative", "[Price] >= 0");
                });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "CreatedAtUtc", "Description", "ImageUrl", "Name", "Price", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { new Guid("8f6b2c1e-1a01-4c3a-9b10-000000000001"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Ergonomic 2.4 GHz wireless mouse with silent clicks.", "https://picsum.photos/seed/mouse/600/400", "Wireless Mouse", 19.99m, null },
                    { new Guid("8f6b2c1e-1a01-4c3a-9b10-000000000002"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Tenkeyless mechanical keyboard with brown switches.", "https://picsum.photos/seed/keyboard/600/400", "Mechanical Keyboard", 79.50m, null },
                    { new Guid("8f6b2c1e-1a01-4c3a-9b10-000000000003"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "7-in-1 USB-C hub with HDMI, SD card reader and 100 W pass-through charging.", "https://picsum.photos/seed/hub/600/400", "USB-C Hub", 34.90m, null },
                    { new Guid("8f6b2c1e-1a01-4c3a-9b10-000000000004"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "27-inch QHD IPS monitor, 75 Hz.", "https://picsum.photos/seed/monitor/600/400", "27-inch Monitor", 229.00m, null },
                    { new Guid("8f6b2c1e-1a01-4c3a-9b10-000000000005"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "https://picsum.photos/seed/stand/600/400", "Laptop Stand", 25.00m, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Products_Name",
                table: "Products",
                column: "Name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Products");
        }
    }
}
