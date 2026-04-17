using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace testingCode.Migrations
{
    /// <inheritdoc />
    public partial class newone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tbl_review_tbl_customer_cust_id",
                table: "tbl_review");

            migrationBuilder.DropForeignKey(
                name: "FK_tbl_review_tbl_product_product_id",
                table: "tbl_review");

            migrationBuilder.AddForeignKey(
                name: "FK_tbl_review_customer",
                table: "tbl_review",
                column: "cust_id",
                principalTable: "tbl_customer",
                principalColumn: "cust_id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_tbl_review_product",
                table: "tbl_review",
                column: "product_id",
                principalTable: "tbl_product",
                principalColumn: "product_id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tbl_review_customer",
                table: "tbl_review");

            migrationBuilder.DropForeignKey(
                name: "FK_tbl_review_product",
                table: "tbl_review");

            migrationBuilder.AddForeignKey(
                name: "FK_tbl_review_tbl_customer_cust_id",
                table: "tbl_review",
                column: "cust_id",
                principalTable: "tbl_customer",
                principalColumn: "cust_id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_tbl_review_tbl_product_product_id",
                table: "tbl_review",
                column: "product_id",
                principalTable: "tbl_product",
                principalColumn: "product_id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
