using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MposApi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentSettingsAndTelebirr : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TelebirrCheckoutUrl",
                table: "Payments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TelebirrOutTradeNo",
                table: "Payments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TelebirrPrepayId",
                table: "Payments",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "OrganizationPaymentSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    EnableCash = table.Column<bool>(type: "boolean", nullable: false),
                    EnableChapa = table.Column<bool>(type: "boolean", nullable: false),
                    EnableTelebirr = table.Column<bool>(type: "boolean", nullable: false),
                    TelebirrFabricAppId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TelebirrFabricAppSecret = table.Column<string>(type: "text", nullable: true),
                    TelebirrMerchantAppId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TelebirrMerchantCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    TelebirrPrivateKeyPem = table.Column<string>(type: "text", nullable: true),
                    TelebirrBaseUrl = table.Column<string>(type: "text", nullable: true),
                    TelebirrWebBaseUrl = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationPaymentSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrganizationPaymentSettings_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationPaymentSettings_OrganizationId",
                table: "OrganizationPaymentSettings",
                column: "OrganizationId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrganizationPaymentSettings");

            migrationBuilder.DropColumn(
                name: "TelebirrCheckoutUrl",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "TelebirrOutTradeNo",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "TelebirrPrepayId",
                table: "Payments");
        }
    }
}
