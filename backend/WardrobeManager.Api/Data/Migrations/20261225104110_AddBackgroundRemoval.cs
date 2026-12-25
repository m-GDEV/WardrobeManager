using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WardrobeManager.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261225104110_AddBackgroundRemoval : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "RemoveBackgroundsByDefault",
            table: "User",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "BackgroundRemovalStatus",
            table: "ItemPhoto",
            type: "TEXT",
            nullable: false,
            defaultValue: "NotRequested");

        migrationBuilder.AddCheckConstraint(
            name: "CK_ItemPhoto_BackgroundRemovalStatus",
            table: "ItemPhoto",
            sql: "BackgroundRemovalStatus IN ('NotRequested', 'Pending', 'Done', 'Failed')");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_ItemPhoto_BackgroundRemovalStatus",
            table: "ItemPhoto");

        migrationBuilder.DropColumn(
            name: "RemoveBackgroundsByDefault",
            table: "User");

        migrationBuilder.DropColumn(
            name: "BackgroundRemovalStatus",
            table: "ItemPhoto");
    }
}
