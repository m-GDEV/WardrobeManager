using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WardrobeManager.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261225111005_AddOwnershipStatus : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "OwnershipStatus",
            table: "Item",
            type: "TEXT",
            nullable: false,
            defaultValue: "Owned");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Item_OwnershipStatus",
            table: "Item",
            sql: "OwnershipStatus IN ('Owned', 'Considering')");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_Item_OwnershipStatus",
            table: "Item");

        migrationBuilder.DropColumn(
            name: "OwnershipStatus",
            table: "Item");
    }
}
