using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaFit.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class WardrobeItemCompositeIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WardrobeItems_UserId",
                table: "WardrobeItems");

            migrationBuilder.CreateIndex(
                name: "IX_WardrobeItems_UserId_Category",
                table: "WardrobeItems",
                columns: new[] { "UserId", "Category" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WardrobeItems_UserId_Category",
                table: "WardrobeItems");

            migrationBuilder.CreateIndex(
                name: "IX_WardrobeItems_UserId",
                table: "WardrobeItems",
                column: "UserId");
        }
    }
}
