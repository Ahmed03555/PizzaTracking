using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PizzaTracking.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Performance + correctness migration:
    /// - Fix typos: Orders.RowVersaion → RowVersion, Orders.PreoaringAt → PreparingAt.
    /// - GPS columns: decimal(18,2) (≈1 km precision) → float, matching the double CLR type.
    /// - New indexes: covering menu index, (CategoryId, IsAvailable), unique RefreshTokens.TokenHash.
    /// </summary>
    public partial class PerformanceIndexesAndFixes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(name: "RowVersaion", table: "Orders", newName: "RowVersion");
            migrationBuilder.RenameColumn(name: "PreoaringAt", table: "Orders", newName: "PreparingAt");

            migrationBuilder.AlterColumn<double>(
                name: "DeliveryLatitude", table: "Orders", type: "float", nullable: true,
                oldClrType: typeof(decimal), oldType: "decimal(18,2)", oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "DeliveryLongitude", table: "Orders", type: "float", nullable: true,
                oldClrType: typeof(decimal), oldType: "decimal(18,2)", oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "LastLatitude", table: "Deliveries", type: "float", nullable: true,
                oldClrType: typeof(decimal), oldType: "decimal(9,6)", oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "LastLongitude", table: "Deliveries", type: "float", nullable: true,
                oldClrType: typeof(decimal), oldType: "decimal(9,6)", oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ReplacedByTokenHash", table: "RefreshTokens", type: "nvarchar(256)", maxLength: 256, nullable: true,
                oldClrType: typeof(string), oldType: "nvarchar(max)", oldNullable: true);

            // The composite index starts with CategoryId, so it also serves the FK → old single index is redundant.
            migrationBuilder.CreateIndex(
                name: "IX_Pizzas_CategoryId_IsAvailable",
                table: "Pizzas",
                columns: new[] { "CategoryId", "IsAvailable" });

            migrationBuilder.DropIndex(name: "IX_Pizzas_CategoryId", table: "Pizzas");

            // Covering index for the menu query (no key lookups).
            migrationBuilder.CreateIndex(
                name: "IX_Pizzas_IsDeleted_IsAvailable_Name",
                table: "Pizzas",
                columns: new[] { "IsDeleted", "IsAvailable", "Name" })
                .Annotation("SqlServer:Include", new[] { "Price", "ImageUrl", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_TokenHash",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_RefreshTokens_TokenHash", table: "RefreshTokens");
            migrationBuilder.DropIndex(name: "IX_Pizzas_IsDeleted_IsAvailable_Name", table: "Pizzas");

            migrationBuilder.CreateIndex(name: "IX_Pizzas_CategoryId", table: "Pizzas", column: "CategoryId");
            migrationBuilder.DropIndex(name: "IX_Pizzas_CategoryId_IsAvailable", table: "Pizzas");

            migrationBuilder.AlterColumn<string>(
                name: "ReplacedByTokenHash", table: "RefreshTokens", type: "nvarchar(max)", nullable: true,
                oldClrType: typeof(string), oldType: "nvarchar(256)", oldMaxLength: 256, oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "LastLongitude", table: "Deliveries", type: "decimal(9,6)", nullable: true,
                oldClrType: typeof(double), oldType: "float", oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "LastLatitude", table: "Deliveries", type: "decimal(9,6)", nullable: true,
                oldClrType: typeof(double), oldType: "float", oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "DeliveryLongitude", table: "Orders", type: "decimal(18,2)", nullable: true,
                oldClrType: typeof(double), oldType: "float", oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "DeliveryLatitude", table: "Orders", type: "decimal(18,2)", nullable: true,
                oldClrType: typeof(double), oldType: "float", oldNullable: true);

            migrationBuilder.RenameColumn(name: "PreparingAt", table: "Orders", newName: "PreoaringAt");
            migrationBuilder.RenameColumn(name: "RowVersion", table: "Orders", newName: "RowVersaion");
        }
    }
}
