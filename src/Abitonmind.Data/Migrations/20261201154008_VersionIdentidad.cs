using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Abitonmind.Data.Migrations
{
    /// <inheritdoc />
    public partial class VersionIdentidad : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "VersionIdentidad",
                table: "AspNetUsers",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "VersionIdentidad",
                table: "AspNetUsers");
        }
    }
}
