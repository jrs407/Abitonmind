using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Abitonmind.Data.Migrations
{
    /// <inheritdoc />
    public partial class Versiones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "RegistroHabitos",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "PasosMinimos",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "VersionRepeticion",
                table: "PasosMinimos",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "Habitos",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "DiasCerrados",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "UltimaVersion",
                table: "AspNetUsers",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Version",
                table: "RegistroHabitos");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "PasosMinimos");

            migrationBuilder.DropColumn(
                name: "VersionRepeticion",
                table: "PasosMinimos");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Habitos");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "DiasCerrados");

            migrationBuilder.DropColumn(
                name: "UltimaVersion",
                table: "AspNetUsers");
        }
    }
}
