using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RefugioMascotas.Web.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Pets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Breed = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Age = table.Column<int>(type: "INTEGER", nullable: false),
                    Type = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    CuotaAdopcion = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    CostoAtencion = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    Activo = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pets", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Pets",
                columns: new[] { "Id", "Activo", "Age", "Breed", "CostoAtencion", "CuotaAdopcion", "Description", "Name", "Type" },
                values: new object[,]
                {
                    { 1, true, 3, "Beagle", 1200m, 500m, "Adoptada en campaña de Noviembre.", "Canela", "Perro" },
                    { 2, true, 2, "Angora", 800m, 350m, "Blanca y muy tranquila.", "Nube", "Gato" },
                    { 3, true, 4, "Labrador", 1500m, 600m, "Noble y obediente.", "Bruno", "Perro" },
                    { 4, true, 1, "Maine Coon", 900m, 400m, "Grande, peluda y juguetona.", "Pelusa", "Gato" },
                    { 5, true, 6, "Chihuahua", 700m, 300m, "Pequeño pero valiente.", "Coco", "Perro" },
                    { 6, false, 5, "Poodle", 2500m, 450m, "En tratamiento veterinario.", "Lola", "Perro" },
                    { 7, false, 3, "Bengalí", 1000m, 550m, "Ya fue adoptado.", "Toby", "Gato" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pets_Name",
                table: "Pets",
                column: "Name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Pets");
        }
    }
}
