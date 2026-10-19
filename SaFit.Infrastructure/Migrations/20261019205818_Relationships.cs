using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaFit.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Relationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_WardrobeItems_UserId",
                table: "WardrobeItems",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Outfits_EventId",
                table: "Outfits",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_Outfits_UserId",
                table: "Outfits",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Events_UserId",
                table: "Events",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Events_Users_UserId",
                table: "Events",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Outfits_Events_EventId",
                table: "Outfits",
                column: "EventId",
                principalTable: "Events",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Outfits_Users_UserId",
                table: "Outfits",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_WardrobeItems_Users_UserId",
                table: "WardrobeItems",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Events_Users_UserId",
                table: "Events");

            migrationBuilder.DropForeignKey(
                name: "FK_Outfits_Events_EventId",
                table: "Outfits");

            migrationBuilder.DropForeignKey(
                name: "FK_Outfits_Users_UserId",
                table: "Outfits");

            migrationBuilder.DropForeignKey(
                name: "FK_WardrobeItems_Users_UserId",
                table: "WardrobeItems");

            migrationBuilder.DropIndex(
                name: "IX_WardrobeItems_UserId",
                table: "WardrobeItems");

            migrationBuilder.DropIndex(
                name: "IX_Outfits_EventId",
                table: "Outfits");

            migrationBuilder.DropIndex(
                name: "IX_Outfits_UserId",
                table: "Outfits");

            migrationBuilder.DropIndex(
                name: "IX_Events_UserId",
                table: "Events");
        }
    }
}
