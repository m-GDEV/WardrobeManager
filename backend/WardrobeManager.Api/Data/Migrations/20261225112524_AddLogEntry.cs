using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WardrobeManager.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261225112524_AddLogEntry : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "LogEntry",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                UserId = table.Column<Guid>(type: "TEXT", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                Severity = table.Column<string>(type: "TEXT", nullable: false),
                Origin = table.Column<string>(type: "TEXT", nullable: false),
                Message = table.Column<string>(type: "TEXT", nullable: false),
                Details = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LogEntry", x => x.Id);
                table.CheckConstraint("CK_LogEntry_Details", "length(Details) BETWEEN 1 AND 8000");
                table.CheckConstraint("CK_LogEntry_Message", "length(Message) BETWEEN 1 AND 500");
                table.CheckConstraint("CK_LogEntry_Origin", "Origin IN ('Frontend', 'Backend')");
                table.CheckConstraint("CK_LogEntry_Severity", "Severity IN ('Info', 'Warning', 'Error')");
                table.ForeignKey(
                    name: "FK_LogEntry_User_UserId",
                    column: x => x.UserId,
                    principalTable: "User",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_LogEntry_CreatedAt",
            table: "LogEntry",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_LogEntry_UserId",
            table: "LogEntry",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "LogEntry");
    }
}
