using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WardrobeManager.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261225105859_AddPlannedOutfits : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PlannedOutfit",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                CopiedFromOutfitId = table.Column<Guid>(type: "TEXT", nullable: true),
                IsSkipped = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PlannedOutfit", x => x.Id);
                table.UniqueConstraint("AK_PlannedOutfit_Id_UserId", x => new { x.Id, x.UserId });
                table.ForeignKey(
                    name: "FK_PlannedOutfit_Outfit_CopiedFromOutfitId",
                    column: x => x.CopiedFromOutfitId,
                    principalTable: "Outfit",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_PlannedOutfit_User_UserId",
                    column: x => x.UserId,
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PlannedOutfitItem",
            columns: table => new
            {
                PlannedOutfitId = table.Column<Guid>(type: "TEXT", nullable: false),
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PlannedOutfitItem", x => new { x.PlannedOutfitId, x.ItemId });
                table.ForeignKey(
                    name: "FK_PlannedOutfitItem_Item_ItemId_UserId",
                    columns: x => new { x.ItemId, x.UserId },
                    principalTable: "Item",
                    principalColumns: new[] { "Id", "UserId" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_PlannedOutfitItem_PlannedOutfit_PlannedOutfitId_UserId",
                    columns: x => new { x.PlannedOutfitId, x.UserId },
                    principalTable: "PlannedOutfit",
                    principalColumns: new[] { "Id", "UserId" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PlannedOutfit_CopiedFromOutfitId",
            table: "PlannedOutfit",
            column: "CopiedFromOutfitId");

        migrationBuilder.CreateIndex(
            name: "IX_PlannedOutfit_UserId_Date",
            table: "PlannedOutfit",
            columns: new[] { "UserId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_PlannedOutfitItem_ItemId_UserId",
            table: "PlannedOutfitItem",
            columns: new[] { "ItemId", "UserId" });

        migrationBuilder.CreateIndex(
            name: "IX_PlannedOutfitItem_PlannedOutfitId_UserId",
            table: "PlannedOutfitItem",
            columns: new[] { "PlannedOutfitId", "UserId" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PlannedOutfitItem");

        migrationBuilder.DropTable(
            name: "PlannedOutfit");
    }
}
