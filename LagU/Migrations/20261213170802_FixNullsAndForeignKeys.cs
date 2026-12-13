using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LagU.Migrations;

/// <inheritdoc />
public partial class _20261213170802_FixNullsAndForeignKeys : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_StallItems_Stalls_StallId",
            table: "StallItems");

        migrationBuilder.DropForeignKey(
            name: "FK_StallLinks_Stalls_StallId",
            table: "StallLinks");

        migrationBuilder.AlterColumn<int>(
            name: "StallId",
            table: "StallLinks",
            type: "int",
            nullable: false,
            defaultValue: 0,
            oldClrType: typeof(int),
            oldType: "int",
            oldNullable: true);

        migrationBuilder.AlterColumn<int>(
            name: "StallId",
            table: "StallItems",
            type: "int",
            nullable: false,
            defaultValue: 0,
            oldClrType: typeof(int),
            oldType: "int",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Email",
            table: "Sellers",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "nvarchar(max)",
            oldNullable: true);

        migrationBuilder.AddForeignKey(
            name: "FK_StallItems_Stalls_StallId",
            table: "StallItems",
            column: "StallId",
            principalTable: "Stalls",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_StallLinks_Stalls_StallId",
            table: "StallLinks",
            column: "StallId",
            principalTable: "Stalls",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_StallItems_Stalls_StallId",
            table: "StallItems");

        migrationBuilder.DropForeignKey(
            name: "FK_StallLinks_Stalls_StallId",
            table: "StallLinks");

        migrationBuilder.AlterColumn<int>(
            name: "StallId",
            table: "StallLinks",
            type: "int",
            nullable: true,
            oldClrType: typeof(int),
            oldType: "int");

        migrationBuilder.AlterColumn<int>(
            name: "StallId",
            table: "StallItems",
            type: "int",
            nullable: true,
            oldClrType: typeof(int),
            oldType: "int");

        migrationBuilder.AlterColumn<string>(
            name: "Email",
            table: "Sellers",
            type: "nvarchar(max)",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "nvarchar(max)");

        migrationBuilder.AddForeignKey(
            name: "FK_StallItems_Stalls_StallId",
            table: "StallItems",
            column: "StallId",
            principalTable: "Stalls",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_StallLinks_Stalls_StallId",
            table: "StallLinks",
            column: "StallId",
            principalTable: "Stalls",
            principalColumn: "Id");
    }
}
