using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Abitonmind.Data.Migrations
{
    /// <inheritdoc />
    public partial class MarcasDesmarcadas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Desmarcado",
                table: "RegistroHabitos",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Desmarcado",
                table: "RegistroHabitos");
        }
    }
}
