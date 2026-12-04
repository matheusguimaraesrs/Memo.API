using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Memo.Infra.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceFirstInstallmentOffsetWithDueDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "FirstInstallmentDueDate",
                table: "Sale",
                type: "date",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "Sale" AS sale
                SET "FirstInstallmentDueDate" = COALESCE(
                    (
                        SELECT MIN(installment."DueDate")
                        FROM "Installments" AS installment
                        WHERE installment."SaleId" = sale."Id"
                          AND installment."InstallmentNumber" = 1
                          AND installment."IsDeleted" = false
                    ),
                    (
                        SELECT MIN(installment."DueDate")
                        FROM "Installments" AS installment
                        WHERE installment."SaleId" = sale."Id"
                          AND installment."InstallmentNumber" = 1
                    ),
                    (
                        SELECT invoice."BillingDate" + sale."FirstInstallmentDaysAfterBilling"
                        FROM "Invoices" AS invoice
                        WHERE invoice."SaleId" = sale."Id"
                    ),
                    sale."SaleDate"::date + sale."FirstInstallmentDaysAfterBilling"
                )
                WHERE sale."InstallmentCount" > 1;
                """);

            migrationBuilder.DropColumn(
                name: "FirstInstallmentDaysAfterBilling",
                table: "Sale");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FirstInstallmentDaysAfterBilling",
                table: "Sale",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                UPDATE "Sale"
                SET "FirstInstallmentDaysAfterBilling" =
                    GREATEST("FirstInstallmentDueDate" - "SaleDate"::date, 0)
                WHERE "FirstInstallmentDueDate" IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "FirstInstallmentDueDate",
                table: "Sale");
        }
    }
}
