using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WardrobeManager.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261225110424_AddPreferredCombinations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PreferredCombination",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PreferredCombination", x => x.Id);
                table.UniqueConstraint("AK_PreferredCombination_Id_UserId", x => new { x.Id, x.UserId });
                table.ForeignKey(
                    name: "FK_PreferredCombination_User_UserId",
                    column: x => x.UserId,
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PreferredCombinationItem",
            columns: table => new
            {
                PreferredCombinationId = table.Column<Guid>(type: "TEXT", nullable: false),
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PreferredCombinationItem", x => new { x.PreferredCombinationId, x.ItemId });
                table.ForeignKey(
                    name: "FK_PreferredCombinationItem_Item_ItemId_UserId",
                    columns: x => new { x.ItemId, x.UserId },
                    principalTable: "Item",
                    principalColumns: new[] { "Id", "UserId" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_PreferredCombinationItem_PreferredCombination_PreferredCombinationId_UserId",
                    columns: x => new { x.PreferredCombinationId, x.UserId },
                    principalTable: "PreferredCombination",
                    principalColumns: new[] { "Id", "UserId" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PreferredCombination_UserId",
            table: "PreferredCombination",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_PreferredCombinationItem_ItemId_UserId",
            table: "PreferredCombinationItem",
            columns: new[] { "ItemId", "UserId" });

        migrationBuilder.CreateIndex(
            name: "IX_PreferredCombinationItem_PreferredCombinationId_UserId",
            table: "PreferredCombinationItem",
            columns: new[] { "PreferredCombinationId", "UserId" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PreferredCombinationItem");

        migrationBuilder.DropTable(
            name: "PreferredCombination");
    }
}
