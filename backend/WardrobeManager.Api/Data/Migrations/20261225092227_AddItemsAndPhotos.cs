using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WardrobeManager.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261225092227_AddItemsAndPhotos : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Item",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Item", x => x.Id);
                table.UniqueConstraint("AK_Item_Id_UserId", x => new { x.Id, x.UserId });
                table.ForeignKey(
                    name: "FK_Item_User_UserId",
                    column: x => x.UserId,
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ItemPhoto",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                SortOrder = table.Column<int>(type: "INTEGER", nullable: false),
                UploadId = table.Column<Guid>(type: "TEXT", nullable: false),
                FileHash = table.Column<string>(type: "TEXT", nullable: false),
                Format = table.Column<string>(type: "TEXT", nullable: false),
                Width = table.Column<int>(type: "INTEGER", nullable: false),
                Height = table.Column<int>(type: "INTEGER", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ItemPhoto", x => x.Id);
                table.CheckConstraint("CK_ItemPhoto_FileHash", "length(FileHash) = 64");
                table.CheckConstraint("CK_ItemPhoto_Format", "Format IN ('Jpeg', 'Png', 'Heic')");
                table.CheckConstraint("CK_ItemPhoto_Size", "Width > 0 AND Height > 0");
                table.CheckConstraint("CK_ItemPhoto_SortOrder", "SortOrder >= 0");
                table.ForeignKey(
                    name: "FK_ItemPhoto_Item_ItemId_UserId",
                    columns: x => new { x.ItemId, x.UserId },
                    principalTable: "Item",
                    principalColumns: new[] { "Id", "UserId" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Item_UserId_CreatedAt",
            table: "Item",
            columns: new[] { "UserId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ItemPhoto_ItemId_SortOrder",
            table: "ItemPhoto",
            columns: new[] { "ItemId", "SortOrder" });

        migrationBuilder.CreateIndex(
            name: "IX_ItemPhoto_ItemId_UserId",
            table: "ItemPhoto",
            columns: new[] { "ItemId", "UserId" });

        migrationBuilder.CreateIndex(
            name: "IX_ItemPhoto_UserId_UploadId",
            table: "ItemPhoto",
            columns: new[] { "UserId", "UploadId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ItemPhoto");

        migrationBuilder.DropTable(
            name: "Item");
    }
}
