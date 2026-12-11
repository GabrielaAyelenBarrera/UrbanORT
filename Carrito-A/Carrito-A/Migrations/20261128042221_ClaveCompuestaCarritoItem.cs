using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Carrito_A.Migrations
{
    /// <inheritdoc />
    public partial class ClaveCompuestaCarritoItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_CarritoItems",
                table: "CarritoItems");

            migrationBuilder.DropIndex(
                name: "IX_CarritoItems_CarritoId_ProductoId",
                table: "CarritoItems");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "CarritoItems");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CarritoItems",
                table: "CarritoItems",
                columns: new[] { "CarritoId", "ProductoId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_CarritoItems",
                table: "CarritoItems");

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "CarritoItems",
                type: "int",
                nullable: false,
                defaultValue: 0)
                .Annotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CarritoItems",
                table: "CarritoItems",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_CarritoItems_CarritoId_ProductoId",
                table: "CarritoItems",
                columns: new[] { "CarritoId", "ProductoId" },
                unique: true);
        }
    }
}
