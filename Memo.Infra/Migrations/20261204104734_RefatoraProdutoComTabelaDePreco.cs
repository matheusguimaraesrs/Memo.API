using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Memo.Infra.Migrations
{
    /// <inheritdoc />
    public partial class RefatoraProdutoComTabelaDePreco : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_CompanyId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_Name",
                table: "Products");

            migrationBuilder.AddColumn<decimal>(
                name: "FullLoadPrice",
                table: "SaleItems",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ProductCode",
                table: "SaleItems",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProductLine",
                table: "SaleItems",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProductName",
                table: "SaleItems",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal[]>(
                name: "TierPrices",
                table: "SaleItems",
                type: "numeric(12,2)[]",
                nullable: false,
                defaultValue: new decimal[0]);

            migrationBuilder.AddColumn<decimal[]>(
                name: "TierStartsKg",
                table: "SaleItems",
                type: "numeric(10,3)[]",
                nullable: false,
                defaultValue: new decimal[0]);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitWeightKg",
                table: "SaleItems",
                type: "numeric(10,3)",
                precision: 10,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsFullLoad",
                table: "Sale",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalWeightKg",
                table: "Sale",
                type: "numeric(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Products",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Products",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Line",
                table: "Products",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "WeightKg",
                table: "Products",
                type: "numeric(10,3)",
                precision: 10,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "PriceTables",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ReferenceMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    TierStartsKg = table.Column<decimal[]>(type: "numeric(10,3)[]", nullable: false),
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
                    table.PrimaryKey("PK_PriceTables", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PriceTables_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PriceTableItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PriceTableId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    TierPrices = table.Column<decimal[]>(type: "numeric(12,2)[]", nullable: false),
                    FullLoadPrice = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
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
                    table.PrimaryKey("PK_PriceTableItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PriceTableItems_PriceTables_PriceTableId",
                        column: x => x.PriceTableId,
                        principalTable: "PriceTables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PriceTableItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Preserva os dados existentes antes de remover o preço do produto e criar os índices.
            // Produtos antigos recebem um código provisório e ficam sem peso até serem editados.
            migrationBuilder.Sql("""
                UPDATE "Products" AS product
                SET "Code" = 'ANT-' || numbered.position, "Line" = 'Sem linha'
                FROM (
                    SELECT "Id", row_number() OVER (PARTITION BY "CompanyId" ORDER BY "CreatedAt", "Id") AS position
                    FROM "Products"
                ) AS numbered
                WHERE product."Id" = numbered."Id";
                """);

            // O preço único de cada produto vira uma tabela com uma só faixa de peso.
            migrationBuilder.Sql("""
                INSERT INTO "PriceTables" ("Id", "CompanyId", "Name", "ReferenceMonth", "TierStartsKg", "CreatedAt", "IsDeleted")
                SELECT gen_random_uuid(), "CompanyId", 'Preços anteriores', date_trunc('month', now())::date,
                       ARRAY[0]::numeric(10,3)[], now(), false
                FROM "Products"
                WHERE NOT "IsDeleted"
                GROUP BY "CompanyId";

                INSERT INTO "PriceTableItems" ("Id", "PriceTableId", "ProductId", "TierPrices", "FullLoadPrice", "CreatedAt", "IsDeleted")
                SELECT gen_random_uuid(), price_table."Id", product."Id",
                       ARRAY[product."UnitPrice"]::numeric(12,2)[], product."UnitPrice", now(), false
                FROM "Products" AS product
                JOIN "PriceTables" AS price_table ON price_table."CompanyId" = product."CompanyId"
                WHERE NOT product."IsDeleted";
                """);

            // Vendas existentes passam a guardar a própria cópia do produto e do preço praticado.
            migrationBuilder.Sql("""
                UPDATE "SaleItems" AS item
                SET "ProductCode" = product."Code",
                    "ProductLine" = product."Line",
                    "ProductName" = product."Name",
                    "TierStartsKg" = ARRAY[0]::numeric(10,3)[],
                    "TierPrices" = ARRAY[item."UnitPrice"]::numeric(12,2)[],
                    "FullLoadPrice" = item."UnitPrice"
                FROM "Products" AS product
                WHERE item."ProductId" = product."Id";
                """);

            migrationBuilder.DropColumn(
                name: "UnitPrice",
                table: "Products");

            migrationBuilder.CreateIndex(
                name: "IX_Products_CompanyId_Code",
                table: "Products",
                columns: new[] { "CompanyId", "Code" },
                unique: true,
                filter: " \"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_PriceTableItems_PriceTableId_ProductId",
                table: "PriceTableItems",
                columns: new[] { "PriceTableId", "ProductId" },
                unique: true,
                filter: " \"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_PriceTableItems_ProductId",
                table: "PriceTableItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_PriceTables_CompanyId",
                table: "PriceTables",
                column: "CompanyId",
                unique: true,
                filter: " \"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "UnitPrice",
                table: "Products",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.Sql("""
                UPDATE "Products" AS product
                SET "UnitPrice" = item."TierPrices"[1]
                FROM "PriceTableItems" AS item
                WHERE item."ProductId" = product."Id" AND NOT item."IsDeleted";
                """);

            migrationBuilder.DropTable(
                name: "PriceTableItems");

            migrationBuilder.DropTable(
                name: "PriceTables");

            migrationBuilder.DropIndex(
                name: "IX_Products_CompanyId_Code",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "FullLoadPrice",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "ProductCode",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "ProductLine",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "ProductName",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "TierPrices",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "TierStartsKg",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "UnitWeightKg",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "IsFullLoad",
                table: "Sale");

            migrationBuilder.DropColumn(
                name: "TotalWeightKg",
                table: "Sale");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Line",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "WeightKg",
                table: "Products");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Products",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.CreateIndex(
                name: "IX_Products_CompanyId",
                table: "Products",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_Name",
                table: "Products",
                column: "Name",
                unique: true,
                filter: " \"IsDeleted\" = false");
        }
    }
}
