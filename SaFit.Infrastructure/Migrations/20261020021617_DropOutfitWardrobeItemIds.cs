using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaFit.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DropOutfitWardrobeItemIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WardrobeItemIds",
                table: "Outfits");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<Guid>>(
                name: "WardrobeItemIds",
                table: "Outfits",
                type: "uuid[]",
                nullable: false);
        }
    }
}
