using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WardrobeManager.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261225225633_AddSizesAndTutorial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "HasSeenTutorial",
            table: "User",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "Size",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: false, collation: "NOCASE")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Size", x => x.Id);
                table.CheckConstraint("CK_Size_Name", "length(trim(Name)) BETWEEN 1 AND 30");
                table.ForeignKey(
                    name: "FK_Size_User_UserId",
                    column: x => x.UserId,
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Size_UserId_Name",
            table: "Size",
            columns: new[] { "UserId", "Name" },
            unique: true);

        // Accounts without types get all their lists at the next start, so they're left out here.
        // The ids start with a time in the past and count up, which keeps the sizes in this order and before new ones.
        migrationBuilder.Sql("""
            INSERT INTO "Size" ("Id", "UserId", "Name")
            SELECT printf('01A00000-%04X-7000-8000-%s', Place, hex(randomblob(6))), "UserId", Name
            FROM (SELECT DISTINCT "UserId" FROM "Category")
            CROSS JOIN (SELECT 1 AS Place, 'XS' AS Name UNION ALL SELECT 2, 'S' UNION ALL SELECT 3, 'M' UNION ALL SELECT 4, 'L'
                UNION ALL SELECT 5, 'XL' UNION ALL SELECT 6, 'XXL' UNION ALL SELECT 7, 'One size');
            """);

        // Sizes that people typed in themselves join the list.
        migrationBuilder.Sql("""
            INSERT INTO "Size" ("Id", "UserId", "Name")
            SELECT printf('01A00001-%04X-7000-8000-%s', row_number() OVER (PARTITION BY "UserId" ORDER BY Name) % 65536, hex(randomblob(6))), "UserId", Name
            FROM (SELECT "UserId", min("Size") AS Name FROM "Item" WHERE "Size" IS NOT NULL GROUP BY "UserId", "Size" COLLATE NOCASE) AS typed
            WHERE NOT EXISTS (SELECT 1 FROM "Size" AS known WHERE known."UserId" = typed."UserId" AND known."Name" = typed.Name);
            """);

        // From then on, an item's size is written exactly as in the list.
        migrationBuilder.Sql("""
            UPDATE "Item" SET "Size" = (SELECT known."Name" FROM "Size" AS known WHERE known."UserId" = "Item"."UserId" AND known."Name" = "Item"."Size")
            WHERE "Size" IS NOT NULL;
            """);

        // The word said more about the database than about the clothes. A name the user chose stays.
        migrationBuilder.Sql("""
            UPDATE "Category" SET "Name" = replace("Name", ' (unspecified)', '')
            WHERE "IsDefaultForGroup" AND "Name" LIKE '_% (unspecified)' AND NOT EXISTS (
                SELECT 1 FROM "Category" AS other
                WHERE other."UserId" = "Category"."UserId" AND other."ClothingGroup" = "Category"."ClothingGroup" AND other."Name" = replace("Category"."Name", ' (unspecified)', ''));
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Size");

        migrationBuilder.DropColumn(
            name: "HasSeenTutorial",
            table: "User");
    }
}
