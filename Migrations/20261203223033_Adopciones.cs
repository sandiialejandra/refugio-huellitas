using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RefugioMascotas.Web.Migrations
{
    /// <inheritdoc />
    public partial class Adopciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Adoptions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Fecha = table.Column<DateTime>(type: "TEXT", nullable: false),
                    AdopterName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    PetId = table.Column<int>(type: "INTEGER", nullable: false),
                    AccessoryKitCount = table.Column<int>(type: "INTEGER", nullable: false),
                    CuotaAdopcion = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    PrecioKit = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "TEXT", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Adoptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Adoptions_Pets_PetId",
                        column: x => x.PetId,
                        principalTable: "Pets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Adoptions_PetId",
                table: "Adoptions",
                column: "PetId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Adoptions");
        }
    }
}
