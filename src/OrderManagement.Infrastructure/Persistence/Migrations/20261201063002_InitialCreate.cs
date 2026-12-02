using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace OrderManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CustomerId = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    SalesChannel = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    PaymentMethod = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ShippingAddress_Street = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ShippingAddress_Number = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ShippingAddress_Complement = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ShippingAddress_District = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ShippingAddress_City = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ShippingAddress_State = table.Column<string>(type: "TEXT", maxLength: 2, nullable: false),
                    ShippingAddress_ZipCode = table.Column<string>(type: "TEXT", maxLength: 8, nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Subtotal = table.Column<long>(type: "INTEGER", nullable: false),
                    Discount = table.Column<long>(type: "INTEGER", nullable: false),
                    ShippingCost = table.Column<long>(type: "INTEGER", nullable: false),
                    Total = table.Column<long>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<long>(type: "INTEGER", nullable: false),
                    UpdatedAt = table.Column<long>(type: "INTEGER", nullable: false),
                    Version = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ShippingRates",
                columns: table => new
                {
                    State = table.Column<string>(type: "TEXT", maxLength: 2, nullable: false),
                    Amount = table.Column<long>(type: "INTEGER", nullable: false),
                    FreeShippingThreshold = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShippingRates", x => x.State);
                });

            migrationBuilder.CreateTable(
                name: "OrderItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OrderId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Sku = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    UnitPrice = table.Column<long>(type: "INTEGER", nullable: false),
                    Subtotal = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderItems_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrderStatusHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OrderId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PreviousStatus = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    NewStatus = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    OccurredAt = table.Column<long>(type: "INTEGER", nullable: false),
                    Responsible = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Note = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderStatusHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderStatusHistory_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "ShippingRates",
                columns: new[] { "State", "Amount", "FreeShippingThreshold" },
                values: new object[,]
                {
                    { "AC", 3000L, 30000L },
                    { "AL", 3000L, 30000L },
                    { "AM", 3000L, 30000L },
                    { "AP", 3000L, 30000L },
                    { "BA", 3000L, 30000L },
                    { "CE", 3000L, 30000L },
                    { "DF", 3000L, 30000L },
                    { "ES", 2000L, 30000L },
                    { "GO", 3000L, 30000L },
                    { "MA", 3000L, 30000L },
                    { "MG", 2000L, 30000L },
                    { "MS", 3000L, 30000L },
                    { "MT", 3000L, 30000L },
                    { "PA", 3000L, 30000L },
                    { "PB", 3000L, 30000L },
                    { "PE", 3000L, 30000L },
                    { "PI", 3000L, 30000L },
                    { "PR", 2000L, 30000L },
                    { "RJ", 2000L, 30000L },
                    { "RN", 3000L, 30000L },
                    { "RO", 3000L, 30000L },
                    { "RR", 3000L, 30000L },
                    { "RS", 2000L, 30000L },
                    { "SC", 2000L, 30000L },
                    { "SE", 3000L, 30000L },
                    { "SP", 1500L, 30000L },
                    { "TO", 3000L, 30000L }
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_OrderId_Sku",
                table: "OrderItems",
                columns: new[] { "OrderId", "Sku" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatusHistory_OrderId",
                table: "OrderStatusHistory",
                column: "OrderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderItems");

            migrationBuilder.DropTable(
                name: "OrderStatusHistory");

            migrationBuilder.DropTable(
                name: "ShippingRates");

            migrationBuilder.DropTable(
                name: "Orders");
        }
    }
}
