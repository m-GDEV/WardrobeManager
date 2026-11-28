using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WardrobeManager.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddClothingItemImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClothingItemImages",
                columns: table => new
                {
                    ClothingItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    ImageGuid = table.Column<Guid>(type: "TEXT", nullable: false),
                    IsPrimary = table.Column<bool>(type: "INTEGER", nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClothingItemImages", x => new { x.ClothingItemId, x.ImageGuid });
                    table.ForeignKey(
                        name: "FK_ClothingItemImages_ClothingItems_ClothingItemId",
                        column: x => x.ClothingItemId,
                        principalTable: "ClothingItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Copy each item's stored single image into the new table as
            // its primary row. Items without an image copy nothing. The
            // old ImageGuid column is left untouched.
            migrationBuilder.Sql(@"
                INSERT INTO ""ClothingItemImages"" (""ClothingItemId"", ""ImageGuid"", ""IsPrimary"", ""SortOrder"")
                SELECT ""Id"", ""ImageGuid"", 1, 0 FROM ""ClothingItems"" WHERE ""ImageGuid"" IS NOT NULL;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClothingItemImages");
        }
    }
}
