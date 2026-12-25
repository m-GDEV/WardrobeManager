using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WardrobeManager.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261225102517_AddTypesColoursAndSeasons : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "CategoryId",
            table: "Item",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Name",
            table: "Item",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Notes",
            table: "Item",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Size",
            table: "Item",
            type: "TEXT",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Category",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                ClothingGroup = table.Column<string>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: false, collation: "NOCASE"),
                IsDefaultForGroup = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Category", x => x.Id);
                table.UniqueConstraint("AK_Category_Id_UserId", x => new { x.Id, x.UserId });
                table.CheckConstraint("CK_Category_ClothingGroup", "ClothingGroup IN ('Hat', 'Outerwear', 'Top', 'Bottom', 'OnePiece', 'SocksAndUnderwear', 'Shoe', 'Bag', 'Accessory', 'SleepAndSwim', 'Sportswear')");
                table.CheckConstraint("CK_Category_Name", "length(trim(Name)) BETWEEN 1 AND 50");
                table.ForeignKey(
                    name: "FK_Category_User_UserId",
                    column: x => x.UserId,
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Colour",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: false, collation: "NOCASE"),
                Hex = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Colour", x => x.Id);
                table.UniqueConstraint("AK_Colour_Id_UserId", x => new { x.Id, x.UserId });
                table.CheckConstraint("CK_Colour_Hex", "length(Hex) = 7 AND Hex GLOB '#[0-9a-f][0-9a-f][0-9a-f][0-9a-f][0-9a-f][0-9a-f]'");
                table.CheckConstraint("CK_Colour_Name", "length(trim(Name)) BETWEEN 1 AND 50");
                table.ForeignKey(
                    name: "FK_Colour_User_UserId",
                    column: x => x.UserId,
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Season",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: false, collation: "NOCASE")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Season", x => x.Id);
                table.UniqueConstraint("AK_Season_Id_UserId", x => new { x.Id, x.UserId });
                table.CheckConstraint("CK_Season_Name", "length(trim(Name)) BETWEEN 1 AND 50");
                table.ForeignKey(
                    name: "FK_Season_User_UserId",
                    column: x => x.UserId,
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ItemColour",
            columns: table => new
            {
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                ColourId = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ItemColour", x => new { x.ItemId, x.ColourId });
                table.ForeignKey(
                    name: "FK_ItemColour_Colour_ColourId_UserId",
                    columns: x => new { x.ColourId, x.UserId },
                    principalTable: "Colour",
                    principalColumns: new[] { "Id", "UserId" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ItemColour_Item_ItemId_UserId",
                    columns: x => new { x.ItemId, x.UserId },
                    principalTable: "Item",
                    principalColumns: new[] { "Id", "UserId" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ItemSeason",
            columns: table => new
            {
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                SeasonId = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ItemSeason", x => new { x.ItemId, x.SeasonId });
                table.ForeignKey(
                    name: "FK_ItemSeason_Item_ItemId_UserId",
                    columns: x => new { x.ItemId, x.UserId },
                    principalTable: "Item",
                    principalColumns: new[] { "Id", "UserId" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ItemSeason_Season_SeasonId_UserId",
                    columns: x => new { x.SeasonId, x.UserId },
                    principalTable: "Season",
                    principalColumns: new[] { "Id", "UserId" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Item_CategoryId_UserId",
            table: "Item",
            columns: new[] { "CategoryId", "UserId" });

        migrationBuilder.AddCheckConstraint(
            name: "CK_Item_Name",
            table: "Item",
            sql: "length(trim(Name)) BETWEEN 1 AND 100");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Item_Notes",
            table: "Item",
            sql: "length(trim(Notes)) BETWEEN 1 AND 2000");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Item_Size",
            table: "Item",
            sql: "length(trim(Size)) BETWEEN 1 AND 30");

        migrationBuilder.CreateIndex(
            name: "IX_Category_UserId_ClothingGroup",
            table: "Category",
            columns: new[] { "UserId", "ClothingGroup" },
            unique: true,
            filter: "IsDefaultForGroup");

        migrationBuilder.CreateIndex(
            name: "IX_Category_UserId_ClothingGroup_Name",
            table: "Category",
            columns: new[] { "UserId", "ClothingGroup", "Name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Colour_UserId_Name",
            table: "Colour",
            columns: new[] { "UserId", "Name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ItemColour_ColourId_UserId",
            table: "ItemColour",
            columns: new[] { "ColourId", "UserId" });

        migrationBuilder.CreateIndex(
            name: "IX_ItemColour_ItemId_UserId",
            table: "ItemColour",
            columns: new[] { "ItemId", "UserId" });

        migrationBuilder.CreateIndex(
            name: "IX_ItemSeason_ItemId_UserId",
            table: "ItemSeason",
            columns: new[] { "ItemId", "UserId" });

        migrationBuilder.CreateIndex(
            name: "IX_ItemSeason_SeasonId_UserId",
            table: "ItemSeason",
            columns: new[] { "SeasonId", "UserId" });

        migrationBuilder.CreateIndex(
            name: "IX_Season_UserId_Name",
            table: "Season",
            columns: new[] { "UserId", "Name" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Item_Category_CategoryId_UserId",
            table: "Item",
            columns: new[] { "CategoryId", "UserId" },
            principalTable: "Category",
            principalColumns: new[] { "Id", "UserId" },
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Item_Category_CategoryId_UserId",
            table: "Item");

        migrationBuilder.DropTable(
            name: "Category");

        migrationBuilder.DropTable(
            name: "ItemColour");

        migrationBuilder.DropTable(
            name: "ItemSeason");

        migrationBuilder.DropTable(
            name: "Colour");

        migrationBuilder.DropTable(
            name: "Season");

        migrationBuilder.DropIndex(
            name: "IX_Item_CategoryId_UserId",
            table: "Item");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Item_Name",
            table: "Item");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Item_Notes",
            table: "Item");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Item_Size",
            table: "Item");

        migrationBuilder.DropColumn(
            name: "CategoryId",
            table: "Item");

        migrationBuilder.DropColumn(
            name: "Name",
            table: "Item");

        migrationBuilder.DropColumn(
            name: "Notes",
            table: "Item");

        migrationBuilder.DropColumn(
            name: "Size",
            table: "Item");
    }
}
