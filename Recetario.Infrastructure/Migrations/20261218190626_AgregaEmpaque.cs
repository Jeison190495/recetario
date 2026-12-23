using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Recetario.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregaEmpaque : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CostoEmpaque",
                table: "Recetas");

            migrationBuilder.DropColumn(
                name: "RequiereEmpaque",
                table: "Recetas");

            migrationBuilder.AddColumn<int>(
                name: "EmpaqueId",
                table: "Recetas",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Empaques",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nombre = table.Column<string>(type: "TEXT", nullable: false),
                    UnidadesPorEmpaque = table.Column<int>(type: "INTEGER", nullable: false),
                    Costo = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    PorcentajeManejo = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Empaques", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Recetas_EmpaqueId",
                table: "Recetas",
                column: "EmpaqueId");

            migrationBuilder.AddForeignKey(
                name: "FK_Recetas_Empaques_EmpaqueId",
                table: "Recetas",
                column: "EmpaqueId",
                principalTable: "Empaques",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Recetas_Empaques_EmpaqueId",
                table: "Recetas");

            migrationBuilder.DropTable(
                name: "Empaques");

            migrationBuilder.DropIndex(
                name: "IX_Recetas_EmpaqueId",
                table: "Recetas");

            migrationBuilder.DropColumn(
                name: "EmpaqueId",
                table: "Recetas");

            migrationBuilder.AddColumn<decimal>(
                name: "CostoEmpaque",
                table: "Recetas",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequiereEmpaque",
                table: "Recetas",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }
    }
}
