using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace testingCode.Migrations
{
    /// <inheritdoc />
    public partial class updateCustomeraddgender : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "custmer_image",
                table: "tbl_customer",
                newName: "customer_image");

            migrationBuilder.AddColumn<int>(
                name: "cust_gender",
                table: "tbl_customer",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "cust_gender",
                table: "tbl_customer");

            migrationBuilder.RenameColumn(
                name: "customer_image",
                table: "tbl_customer",
                newName: "custmer_image");
        }
    }
}
