using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Petshop_api.Migrations
{
    /// <inheritdoc />
    public partial class Rename_imageUrl_to_ImageUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "imageUrl",
                table: "Product",
                newName: "ImageUrl");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ImageUrl",
                table: "Product",
                newName: "imageUrl");
        }
    }
}
