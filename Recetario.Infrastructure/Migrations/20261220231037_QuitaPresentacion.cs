using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Recetario.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class QuitaPresentacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Presentacion",
                table: "Ingredientes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Presentacion",
                table: "Ingredientes",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }
    }
}
