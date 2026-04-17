using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace testingCode.Migrations
{
    /// <inheritdoc />
    public partial class gender : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "order_iteam_id",
                table: "tbl_orderitem",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "cust_gender",
                table: "tbl_customer",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateIndex(
                name: "IX_tbl_orderitem_order_iteam_id",
                table: "tbl_orderitem",
                column: "order_iteam_id");

            migrationBuilder.AddForeignKey(
                name: "FK_tbl_orderitem_tbl_order_order_iteam_id",
                table: "tbl_orderitem",
                column: "order_iteam_id",
                principalTable: "tbl_order",
                principalColumn: "order_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tbl_orderitem_tbl_order_order_iteam_id",
                table: "tbl_orderitem");

            migrationBuilder.DropIndex(
                name: "IX_tbl_orderitem_order_iteam_id",
                table: "tbl_orderitem");

            migrationBuilder.DropColumn(
                name: "order_iteam_id",
                table: "tbl_orderitem");

            migrationBuilder.AlterColumn<int>(
                name: "cust_gender",
                table: "tbl_customer",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }
    }
}
