using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace OrderManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCoupons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AppliedCoupon_Code",
                table: "Orders",
                type: "TEXT",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AppliedCoupon_Type",
                table: "Orders",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AppliedCoupon_Value",
                table: "Orders",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Coupons",
                columns: table => new
                {
                    Code = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Type = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Value = table.Column<long>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    ValidFrom = table.Column<long>(type: "INTEGER", nullable: false),
                    ValidUntil = table.Column<long>(type: "INTEGER", nullable: false),
                    MinimumOrderValue = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Coupons", x => x.Code);
                });

            migrationBuilder.InsertData(
                table: "Coupons",
                columns: new[] { "Code", "IsActive", "MinimumOrderValue", "Type", "ValidFrom", "ValidUntil", "Value" },
                values: new object[,]
                {
                    { "BEMVINDO10", true, null, "Percentage", 1308730023936000000L, 1356555313151979520L, 1000L },
                    { "DESCONTO20", true, 10000L, "FixedAmount", 1308730023936000000L, 1356555313151979520L, 2000L },
                    { "EXPIRADO", true, null, "Percentage", 1308084166656000000L, 1308730023935979520L, 1500L },
                    { "INATIVO", false, null, "FixedAmount", 1308730023936000000L, 1356555313151979520L, 1000L }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Coupons");

            migrationBuilder.DropColumn(
                name: "AppliedCoupon_Code",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "AppliedCoupon_Type",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "AppliedCoupon_Value",
                table: "Orders");
        }
    }
}
