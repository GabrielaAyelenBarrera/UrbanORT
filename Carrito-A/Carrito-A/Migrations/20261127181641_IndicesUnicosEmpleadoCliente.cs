using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Carrito_A.Migrations
{
    /// <inheritdoc />
    public partial class IndicesUnicosEmpleadoCliente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Personas_IdentificacionUnica",
                table: "Personas",
                column: "IdentificacionUnica",
                unique: true,
                filter: "[IdentificacionUnica] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Personas_Legajo",
                table: "Personas",
                column: "Legajo",
                unique: true,
                filter: "[Legajo] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Personas_IdentificacionUnica",
                table: "Personas");

            migrationBuilder.DropIndex(
                name: "IX_Personas_Legajo",
                table: "Personas");
        }
    }
}
