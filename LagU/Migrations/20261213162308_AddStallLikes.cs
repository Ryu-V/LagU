using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LagU.Migrations;

/// <inheritdoc />
public partial class _20261213162308_AddStallLikes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "StallLikes",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StallId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<int>(type: "int", nullable: false),
                LikedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StallLikes", x => x.Id);
                table.ForeignKey(
                    name: "FK_StallLikes_Stalls_StallId",
                    column: x => x.StallId,
                    principalTable: "Stalls",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StallLikes_StallId_UserId",
            table: "StallLikes",
            columns: new[] { "StallId", "UserId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StallLikes");
    }
}
