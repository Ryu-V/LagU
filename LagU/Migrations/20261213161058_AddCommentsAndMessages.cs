using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LagU.Migrations;

/// <inheritdoc />
public partial class _20261213161058_AddCommentsAndMessages : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "StallComments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StallId = table.Column<int>(type: "int", nullable: false),
                AuthorName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                SellerReply = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StallComments", x => x.Id);
                table.ForeignKey(
                    name: "FK_StallComments_Stalls_StallId",
                    column: x => x.StallId,
                    principalTable: "Stalls",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StallMessages",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StallId = table.Column<int>(type: "int", nullable: false),
                BuyerId = table.Column<int>(type: "int", nullable: true),
                SenderName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                IsFromSeller = table.Column<bool>(type: "bit", nullable: false),
                IsRead = table.Column<bool>(type: "bit", nullable: false),
                SentAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StallMessages", x => x.Id);
                table.ForeignKey(
                    name: "FK_StallMessages_Stalls_StallId",
                    column: x => x.StallId,
                    principalTable: "Stalls",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StallComments_StallId",
            table: "StallComments",
            column: "StallId");

        migrationBuilder.CreateIndex(
            name: "IX_StallMessages_StallId",
            table: "StallMessages",
            column: "StallId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StallComments");

        migrationBuilder.DropTable(
            name: "StallMessages");
    }
}
