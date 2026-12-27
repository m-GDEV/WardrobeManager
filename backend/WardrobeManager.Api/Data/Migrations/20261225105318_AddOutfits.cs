using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WardrobeManager.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261225105318_AddOutfits : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Outfit",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Outfit", x => x.Id);
                table.UniqueConstraint("AK_Outfit_Id_UserId", x => new { x.Id, x.UserId });
                table.CheckConstraint("CK_Outfit_Name", "length(trim(Name)) BETWEEN 1 AND 100");
                table.ForeignKey(
                    name: "FK_Outfit_User_UserId",
                    column: x => x.UserId,
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "OutfitItem",
            columns: table => new
            {
                OutfitId = table.Column<Guid>(type: "TEXT", nullable: false),
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OutfitItem", x => new { x.OutfitId, x.ItemId });
                table.ForeignKey(
                    name: "FK_OutfitItem_Item_ItemId_UserId",
                    columns: x => new { x.ItemId, x.UserId },
                    principalTable: "Item",
                    principalColumns: new[] { "Id", "UserId" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_OutfitItem_Outfit_OutfitId_UserId",
                    columns: x => new { x.OutfitId, x.UserId },
                    principalTable: "Outfit",
                    principalColumns: new[] { "Id", "UserId" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Outfit_UserId_CreatedAt",
            table: "Outfit",
            columns: new[] { "UserId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_OutfitItem_ItemId_UserId",
            table: "OutfitItem",
            columns: new[] { "ItemId", "UserId" });

        migrationBuilder.CreateIndex(
            name: "IX_OutfitItem_OutfitId_UserId",
            table: "OutfitItem",
            columns: new[] { "OutfitId", "UserId" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "OutfitItem");

        migrationBuilder.DropTable(
            name: "Outfit");
    }
}
