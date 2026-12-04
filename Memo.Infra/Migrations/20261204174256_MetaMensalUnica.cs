using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Memo.Infra.Migrations
{
    /// <inheritdoc />
    public partial class MetaMensalUnica : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Passa a existir uma meta por ano: fica a gravada ou alterada por último.
            migrationBuilder.Sql("""
                UPDATE "SalesGoals" SET "IsDeleted" = true, "DeletedAt" = now()
                WHERE "IsDeleted" = false AND "Id" NOT IN (
                    SELECT DISTINCT ON ("Year") "Id" FROM "SalesGoals"
                    WHERE "IsDeleted" = false
                    ORDER BY "Year", COALESCE("UpdatedAt", "CreatedAt") DESC, "Month" DESC);
                """);

            migrationBuilder.DropIndex(
                name: "IX_SalesGoals_Year_Month",
                table: "SalesGoals");

            migrationBuilder.DropColumn(
                name: "Month",
                table: "SalesGoals");

            migrationBuilder.RenameColumn(
                name: "Amount",
                table: "SalesGoals",
                newName: "MonthlyAmount");

            migrationBuilder.CreateIndex(
                name: "IX_SalesGoals_Year",
                table: "SalesGoals",
                column: "Year",
                unique: true,
                filter: " \"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SalesGoals_Year",
                table: "SalesGoals");

            migrationBuilder.RenameColumn(
                name: "MonthlyAmount",
                table: "SalesGoals",
                newName: "Amount");

            migrationBuilder.AddColumn<int>(
                name: "Month",
                table: "SalesGoals",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_SalesGoals_Year_Month",
                table: "SalesGoals",
                columns: new[] { "Year", "Month" },
                unique: true,
                filter: " \"IsDeleted\" = false");
        }
    }
}
