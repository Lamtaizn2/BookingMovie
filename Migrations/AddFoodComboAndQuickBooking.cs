using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace nafCine.Migrations
{
    /// <inheritdoc />
    public partial class AddFoodComboFeature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Tạo bảng Combos (Bắp nước)
            migrationBuilder.CreateTable(
                name: "Combos",
                columns: table => new
                {
                    ComboId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ComboName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Price = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Combos", x => x.ComboId);
                });

            // 2. Tạo bảng BookingCombos (Chi tiết combo trong đơn đặt vé)
            migrationBuilder.CreateTable(
                name: "BookingCombos",
                columns: table => new
                {
                    BookingComboId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BookingId = table.Column<int>(type: "int", nullable: false),
                    ComboId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    UnitPrice = table.Column<decimal>(type: "decimal(10,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingCombos", x => x.BookingComboId);
                    table.ForeignKey(
                        name: "FK_BookingCombos_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "BookingId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BookingCombos_Combos_ComboId",
                        column: x => x.ComboId,
                        principalTable: "Combos",
                        principalColumn: "ComboId",
                        onDelete: ReferentialAction.Cascade);
                });

            // 3. Thêm cột IsActive cho bảng Cinemas (để quản lý rạp đang hoạt động)
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Cinemas",
                type: "bit",
                nullable: false,
                defaultValue: true);

            // 4. Thêm cột City cho bảng Cinemas
            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "Cinemas",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            // 5. Thêm cột cho bảng Bookings (hỗ trợ đặt vé nhanh)
            migrationBuilder.AddColumn<string>(
                name: "CustomerName",
                table: "Bookings",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerPhone",
                table: "Bookings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BookingType",
                table: "Bookings",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Normal");

            migrationBuilder.AddColumn<string>(
                name: "BookingStatus",
                table: "Bookings",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Pending");

            // 6. Thêm index cho các cột mới
            migrationBuilder.CreateIndex(
                name: "IX_BookingCombos_BookingId",
                table: "BookingCombos",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingCombos_ComboId",
                table: "BookingCombos",
                column: "ComboId");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_BookingType",
                table: "Bookings",
                column: "BookingType");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_BookingStatus",
                table: "Bookings",
                column: "BookingStatus");

            migrationBuilder.CreateIndex(
                name: "IX_Cinemas_City",
                table: "Cinemas",
                column: "City");

            migrationBuilder.CreateIndex(
                name: "IX_Cinemas_IsActive",
                table: "Cinemas",
                column: "IsActive");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "BookingCombos");
            migrationBuilder.DropTable(name: "Combos");
            migrationBuilder.DropColumn(name: "IsActive", table: "Cinemas");
            migrationBuilder.DropColumn(name: "City", table: "Cinemas");
            migrationBuilder.DropColumn(name: "CustomerName", table: "Bookings");
            migrationBuilder.DropColumn(name: "CustomerPhone", table: "Bookings");
            migrationBuilder.DropColumn(name: "BookingType", table: "Bookings");
            migrationBuilder.DropColumn(name: "BookingStatus", table: "Bookings");
        }
    }
}