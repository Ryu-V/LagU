using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LagU.Migrations;

/// <inheritdoc />
public partial class _20261212105455_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Sellers",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Role = table.Column<string>(type: "nvarchar(max)", nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                FullName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Email = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Sellers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Stalls",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                SellerId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Category = table.Column<string>(type: "nvarchar(max)", nullable: false),
                SpotName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                LocationNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                OpensAt = table.Column<TimeOnly>(type: "time", nullable: true),
                ClosesAt = table.Column<TimeOnly>(type: "time", nullable: true),
                IsOpen = table.Column<bool>(type: "bit", nullable: false),
                PostedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                DailyMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Payments = table.Column<string>(type: "nvarchar(max)", nullable: false),
                LikesToday = table.Column<int>(type: "int", nullable: false),
                LikesYesterday = table.Column<int>(type: "int", nullable: false),
                CommentsToday = table.Column<int>(type: "int", nullable: false),
                UnansweredComments = table.Column<int>(type: "int", nullable: false),
                CoverImage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                AccentColor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ShowOwner = table.Column<bool>(type: "bit", nullable: false),
                ShowLocation = table.Column<bool>(type: "bit", nullable: false),
                ShowPayments = table.Column<bool>(type: "bit", nullable: false),
                MaxItemsShown = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Stalls", x => x.Id);
                table.ForeignKey(
                    name: "FK_Stalls_Sellers_SellerId",
                    column: x => x.SellerId,
                    principalTable: "Sellers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StallItems",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Price = table.Column<int>(type: "int", nullable: false),
                ImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Status = table.Column<int>(type: "int", nullable: false),
                StallId = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StallItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_StallItems_Stalls_StallId",
                    column: x => x.StallId,
                    principalTable: "Stalls",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "StallLinks",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Label = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Url = table.Column<string>(type: "nvarchar(max)", nullable: false),
                StallId = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StallLinks", x => x.Id);
                table.ForeignKey(
                    name: "FK_StallLinks_Stalls_StallId",
                    column: x => x.StallId,
                    principalTable: "Stalls",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_StallItems_StallId",
            table: "StallItems",
            column: "StallId");

        migrationBuilder.CreateIndex(
            name: "IX_StallLinks_StallId",
            table: "StallLinks",
            column: "StallId");

        migrationBuilder.CreateIndex(
            name: "IX_Stalls_SellerId",
            table: "Stalls",
            column: "SellerId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StallItems");

        migrationBuilder.DropTable(
            name: "StallLinks");

        migrationBuilder.DropTable(
            name: "Stalls");

        migrationBuilder.DropTable(
            name: "Sellers");
    }
}
