using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Carrito_A.Migrations
{
    /// <inheritdoc />
    public partial class StockItemClaveCompuesta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_StockItems",
                table: "StockItems");

            migrationBuilder.DropIndex(
                name: "IX_StockItems_SucursalId_ProductoId",
                table: "StockItems");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "StockItems");

            migrationBuilder.AddPrimaryKey(
                name: "PK_StockItems",
                table: "StockItems",
                columns: new[] { "SucursalId", "ProductoId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_StockItems",
                table: "StockItems");

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "StockItems",
                type: "int",
                nullable: false,
                defaultValue: 0)
                .Annotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddPrimaryKey(
                name: "PK_StockItems",
                table: "StockItems",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_StockItems_SucursalId_ProductoId",
                table: "StockItems",
                columns: new[] { "SucursalId", "ProductoId" },
                unique: true);
        }
    }
}
