using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RefugioMascotas.Web.Data;

#nullable disable

namespace RefugioMascotas.Web.Migrations
{
    /// <summary>
    /// Agrega las tablas para guardar las consultas a los modelos de IA
    /// y las predicciones del modelo de aprendizaje automático.
    /// </summary>
    [DbContext(typeof(RefugioDB))]
    [Migration("20261204090000_TablasIA")]
    public partial class TablasIA : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConsultasIA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Fecha = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Tipo = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Entrada = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Respuesta = table.Column<string>(type: "TEXT", nullable: false),
                    Fuentes = table.Column<string>(type: "TEXT", nullable: true),
                    Modelo = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    DuracionMs = table.Column<int>(type: "INTEGER", nullable: false),
                    Exitosa = table.Column<bool>(type: "INTEGER", nullable: false),
                    PetId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsultasIA", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Predicciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Fecha = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PetId = table.Column<int>(type: "INTEGER", nullable: true),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Tipo = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    Edad = table.Column<int>(type: "INTEGER", nullable: false),
                    Tamano = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    Esterilizado = table.Column<bool>(type: "INTEGER", nullable: false),
                    NecesidadesEspeciales = table.Column<bool>(type: "INTEGER", nullable: false),
                    Cuota = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    Probabilidad = table.Column<double>(type: "REAL", nullable: false),
                    Clase = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Predicciones", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConsultasIA_Fecha",
                table: "ConsultasIA",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_Predicciones_Fecha",
                table: "Predicciones",
                column: "Fecha");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ConsultasIA");
            migrationBuilder.DropTable(name: "Predicciones");
        }
    }
}
