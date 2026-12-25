using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WardrobeManager.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261225103601_AddReview : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsMarkedComplete",
            table: "Item",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateIndex(
            name: "IX_ItemPhoto_UserId_FileHash",
            table: "ItemPhoto",
            columns: new[] { "UserId", "FileHash" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_ItemPhoto_UserId_FileHash",
            table: "ItemPhoto");

        migrationBuilder.DropColumn(
            name: "IsMarkedComplete",
            table: "Item");
    }
}
