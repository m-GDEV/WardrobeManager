using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WardrobeManager.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddItemSeasonsToClothingItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ItemSeasons",
                columns: table => new
                {
                    ClothingItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    Season = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemSeasons", x => new { x.ClothingItemId, x.Season });
                    table.ForeignKey(
                        name: "FK_ItemSeasons_ClothingItems_ClothingItemId",
                        column: x => x.ClothingItemId,
                        principalTable: "ClothingItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Copy each item's stored single season into the new table.
            // Combined values expand to their two base seasons; None means
            // untagged and copies nothing. The old Season column is left
            // untouched. Season values: 1 Fall, 2 Winter, 3 Spring, 4 Summer,
            // 5 FallAndWinter, 6 WinterAndSpring, 7 SpringAndSummer,
            // 8 SummerAndFall.
            migrationBuilder.Sql(@"
                INSERT INTO ""ItemSeasons"" (""ClothingItemId"", ""Season"")
                SELECT ""Id"", ""Season"" FROM ""ClothingItems"" WHERE ""Season"" IN (1, 2, 3, 4);

                INSERT INTO ""ItemSeasons"" (""ClothingItemId"", ""Season"")
                SELECT ""Id"", 1 FROM ""ClothingItems"" WHERE ""Season"" = 5
                UNION ALL
                SELECT ""Id"", 2 FROM ""ClothingItems"" WHERE ""Season"" = 5;

                INSERT INTO ""ItemSeasons"" (""ClothingItemId"", ""Season"")
                SELECT ""Id"", 2 FROM ""ClothingItems"" WHERE ""Season"" = 6
                UNION ALL
                SELECT ""Id"", 3 FROM ""ClothingItems"" WHERE ""Season"" = 6;

                INSERT INTO ""ItemSeasons"" (""ClothingItemId"", ""Season"")
                SELECT ""Id"", 3 FROM ""ClothingItems"" WHERE ""Season"" = 7
                UNION ALL
                SELECT ""Id"", 4 FROM ""ClothingItems"" WHERE ""Season"" = 7;

                INSERT INTO ""ItemSeasons"" (""ClothingItemId"", ""Season"")
                SELECT ""Id"", 4 FROM ""ClothingItems"" WHERE ""Season"" = 8
                UNION ALL
                SELECT ""Id"", 1 FROM ""ClothingItems"" WHERE ""Season"" = 8;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ItemSeasons");
        }
    }
}
