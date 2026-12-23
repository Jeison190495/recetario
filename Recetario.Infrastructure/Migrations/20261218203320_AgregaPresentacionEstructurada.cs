using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Recetario.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregaPresentacionEstructurada : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CantidadPresentacion",
                table: "Ingredientes",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "UnidadPresentacionId",
                table: "Ingredientes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Ingredientes_UnidadPresentacionId",
                table: "Ingredientes",
                column: "UnidadPresentacionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Ingredientes_UnidadesMedida_UnidadPresentacionId",
                table: "Ingredientes",
                column: "UnidadPresentacionId",
                principalTable: "UnidadesMedida",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Ingredientes_UnidadesMedida_UnidadPresentacionId",
                table: "Ingredientes");

            migrationBuilder.DropIndex(
                name: "IX_Ingredientes_UnidadPresentacionId",
                table: "Ingredientes");

            migrationBuilder.DropColumn(
                name: "CantidadPresentacion",
                table: "Ingredientes");

            migrationBuilder.DropColumn(
                name: "UnidadPresentacionId",
                table: "Ingredientes");
        }
    }
}
