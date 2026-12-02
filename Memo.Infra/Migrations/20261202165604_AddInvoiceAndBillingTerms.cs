using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Memo.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoiceAndBillingTerms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FirstInstallmentDaysAfterBilling",
                table: "Sale",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "InstallmentCount",
                table: "Sale",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "InstallmentIntervalDays",
                table: "Sale",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                UPDATE "Sale" AS sale
                SET "InstallmentCount" = terms.installment_count,
                    "FirstInstallmentDaysAfterBilling" =
                        GREATEST(terms.first_due_date - sale."SaleDate"::date, 0),
                    "InstallmentIntervalDays" = CASE
                        WHEN terms.installment_count > 1
                            THEN GREATEST(terms.second_due_date - terms.first_due_date, 1)
                        ELSE 0
                    END
                FROM (
                    SELECT "SaleId",
                           COUNT(*)::integer AS installment_count,
                           MIN("DueDate") FILTER (WHERE "InstallmentNumber" = 1) AS first_due_date,
                           MIN("DueDate") FILTER (WHERE "InstallmentNumber" = 2) AS second_due_date
                    FROM "Installments"
                    WHERE "IsDeleted" = false
                    GROUP BY "SaleId"
                ) AS terms
                WHERE sale."Id" = terms."SaleId";
                """);

            migrationBuilder.CreateTable(
                name: "Invoices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleId = table.Column<Guid>(type: "uuid", nullable: false),
                    InvoiceNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BillingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invoices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Invoices_Sale_SaleId",
                        column: x => x.SaleId,
                        principalTable: "Sale",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_SaleId",
                table: "Invoices",
                column: "SaleId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Invoices");

            migrationBuilder.DropColumn(
                name: "FirstInstallmentDaysAfterBilling",
                table: "Sale");

            migrationBuilder.DropColumn(
                name: "InstallmentCount",
                table: "Sale");

            migrationBuilder.DropColumn(
                name: "InstallmentIntervalDays",
                table: "Sale");
        }
    }
}
