using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Memo.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddCashDueDateToSale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "CashDueDate",
                table: "Sale",
                type: "date",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "Sale" AS sale
                SET "CashDueDate" = (
                    SELECT MIN(installment."DueDate")
                    FROM "Installments" AS installment
                    WHERE installment."SaleId" = sale."Id"
                      AND installment."InstallmentNumber" = 1
                      AND installment."IsDeleted" = false
                )
                WHERE sale."InstallmentCount" = 1
                  AND EXISTS (
                      SELECT 1
                      FROM "Installments" AS installment
                      WHERE installment."SaleId" = sale."Id"
                        AND installment."InstallmentNumber" = 1
                        AND installment."IsDeleted" = false
                  );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CashDueDate",
                table: "Sale");
        }
    }
}
