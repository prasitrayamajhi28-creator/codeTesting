using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace testingCode.Migrations
{
    /// <inheritdoc />
    public partial class updateCustomeraddImage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "custmer_image",
                table: "tbl_customer",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "custmer_image",
                table: "tbl_customer");
        }
    }
}
