using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LagU.Migrations;

/// <inheritdoc />
public partial class _20261216173009_RenameSellerToAppUser : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Stalls_Sellers_SellerId",
            table: "Stalls");

        migrationBuilder.DropPrimaryKey(
            name: "PK_Sellers",
            table: "Sellers");

        migrationBuilder.RenameTable(
            name: "Sellers",
            newName: "AppUser");

        migrationBuilder.AddPrimaryKey(
            name: "PK_AppUser",
            table: "AppUser",
            column: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Stalls_AppUser_SellerId",
            table: "Stalls",
            column: "SellerId",
            principalTable: "AppUser",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Stalls_AppUser_SellerId",
            table: "Stalls");

        migrationBuilder.DropPrimaryKey(
            name: "PK_AppUser",
            table: "AppUser");

        migrationBuilder.RenameTable(
            name: "AppUser",
            newName: "Sellers");

        migrationBuilder.AddPrimaryKey(
            name: "PK_Sellers",
            table: "Sellers",
            column: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Stalls_Sellers_SellerId",
            table: "Stalls",
            column: "SellerId",
            principalTable: "Sellers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
