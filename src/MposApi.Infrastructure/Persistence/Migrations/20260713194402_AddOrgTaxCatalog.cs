using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MposApi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrgTaxCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrderLineTaxes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderLineId = table.Column<Guid>(type: "uuid", nullable: false),
                    TaxDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RatePercent = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    MorTaxCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderLineTaxes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderLineTaxes_OrderLines_OrderLineId",
                        column: x => x.OrderLineId,
                        principalTable: "OrderLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TaxDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RatePercent = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    MorTaxCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TaxDefinitions_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MenuItemTaxes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MenuItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    TaxDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuItemTaxes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MenuItemTaxes_MenuItems_MenuItemId",
                        column: x => x.MenuItemId,
                        principalTable: "MenuItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MenuItemTaxes_TaxDefinitions_TaxDefinitionId",
                        column: x => x.TaxDefinitionId,
                        principalTable: "TaxDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MenuItemTaxes_MenuItemId_TaxDefinitionId",
                table: "MenuItemTaxes",
                columns: new[] { "MenuItemId", "TaxDefinitionId" },
                unique: true,
                filter: "\"DeletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MenuItemTaxes_TaxDefinitionId",
                table: "MenuItemTaxes",
                column: "TaxDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderLineTaxes_OrderLineId",
                table: "OrderLineTaxes",
                column: "OrderLineId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxDefinitions_OrganizationId_Code",
                table: "TaxDefinitions",
                columns: new[] { "OrganizationId", "Code" },
                unique: true,
                filter: "\"DeletedAt\" IS NULL");

            // Backfill default taxes per organization from prior TaxCategory enum semantics.
            migrationBuilder.Sql(
                """
                INSERT INTO "TaxDefinitions" ("Id", "OrganizationId", "Name", "Code", "RatePercent", "MorTaxCode", "IsActive", "SortOrder", "CreatedAt", "UpdatedAt")
                SELECT gen_random_uuid(), o."Id", 'VAT 15%', 'VAT15', 15, 'VAT15', TRUE, 1, NOW(), NOW()
                FROM "Organizations" o
                WHERE o."DeletedAt" IS NULL;

                INSERT INTO "TaxDefinitions" ("Id", "OrganizationId", "Name", "Code", "RatePercent", "MorTaxCode", "IsActive", "SortOrder", "CreatedAt", "UpdatedAt")
                SELECT gen_random_uuid(), o."Id", 'Exempt', 'EXEMPT', 0, 'EXEMPT', TRUE, 2, NOW(), NOW()
                FROM "Organizations" o
                WHERE o."DeletedAt" IS NULL;

                INSERT INTO "TaxDefinitions" ("Id", "OrganizationId", "Name", "Code", "RatePercent", "MorTaxCode", "IsActive", "SortOrder", "CreatedAt", "UpdatedAt")
                SELECT gen_random_uuid(), o."Id", 'Zero-rated', 'VAT0', 0, 'VAT0', TRUE, 3, NOW(), NOW()
                FROM "Organizations" o
                WHERE o."DeletedAt" IS NULL;

                INSERT INTO "MenuItemTaxes" ("Id", "MenuItemId", "TaxDefinitionId", "CreatedAt", "UpdatedAt")
                SELECT gen_random_uuid(), mi."Id", td."Id", NOW(), NOW()
                FROM "MenuItems" mi
                INNER JOIN "TaxDefinitions" td ON td."OrganizationId" = mi."OrganizationId" AND td."DeletedAt" IS NULL
                WHERE mi."DeletedAt" IS NULL
                  AND (
                    (mi."TaxCategory" = 1 AND td."Code" = 'VAT15')
                    OR (mi."TaxCategory" = 2 AND td."Code" = 'EXEMPT')
                    OR (mi."TaxCategory" = 3 AND td."Code" = 'VAT0')
                  );
                """);

            migrationBuilder.DropColumn(
                name: "TaxCategory",
                table: "MenuItems");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TaxCategory",
                table: "MenuItems",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.Sql(
                """
                UPDATE "MenuItems" mi
                SET "TaxCategory" = CASE
                    WHEN EXISTS (
                        SELECT 1 FROM "MenuItemTaxes" mit
                        INNER JOIN "TaxDefinitions" td ON td."Id" = mit."TaxDefinitionId"
                        WHERE mit."MenuItemId" = mi."Id" AND td."Code" = 'EXEMPT' AND mit."DeletedAt" IS NULL)
                        THEN 2
                    WHEN EXISTS (
                        SELECT 1 FROM "MenuItemTaxes" mit
                        INNER JOIN "TaxDefinitions" td ON td."Id" = mit."TaxDefinitionId"
                        WHERE mit."MenuItemId" = mi."Id" AND td."Code" = 'VAT0' AND mit."DeletedAt" IS NULL)
                        THEN 3
                    ELSE 1
                END;
                """);

            migrationBuilder.DropTable(
                name: "MenuItemTaxes");

            migrationBuilder.DropTable(
                name: "OrderLineTaxes");

            migrationBuilder.DropTable(
                name: "TaxDefinitions");
        }
    }
}
