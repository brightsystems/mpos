using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MposApi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddChapaSettlementMor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChapaCheckoutUrl",
                table: "Payments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ChapaReference",
                table: "Payments",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ChapaWebhookEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<string>(type: "text", nullable: false),
                    TxRef = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    RawPayload = table.Column<string>(type: "text", nullable: true),
                    Processed = table.Column<bool>(type: "boolean", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChapaWebhookEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FiscalInvoices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Irn = table.Column<string>(type: "text", nullable: true),
                    SignedQr = table.Column<string>(type: "text", nullable: true),
                    SignedInvoice = table.Column<string>(type: "text", nullable: true),
                    SalesReceiptRrn = table.Column<string>(type: "text", nullable: true),
                    SalesReceiptQr = table.Column<string>(type: "text", nullable: true),
                    DocumentNumber = table.Column<string>(type: "text", nullable: true),
                    MorDocumentType = table.Column<string>(type: "text", nullable: true),
                    TransactionType = table.Column<string>(type: "text", nullable: true),
                    FailureReason = table.Column<string>(type: "text", nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NotifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NotificationPhone = table.Column<string>(type: "text", nullable: true),
                    RetryCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FiscalInvoices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FiscalInvoices_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationMorSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    MorClientId = table.Column<string>(type: "text", nullable: true),
                    MorClientSecret = table.Column<string>(type: "text", nullable: true),
                    MorApiKey = table.Column<string>(type: "text", nullable: true),
                    SellerLegalName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SellerEmail = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SellerPhone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SellerRegion = table.Column<string>(type: "text", nullable: false),
                    SellerWoreda = table.Column<string>(type: "text", nullable: false),
                    SellerVatNumber = table.Column<string>(type: "text", nullable: false),
                    SystemNumber = table.Column<string>(type: "text", nullable: false),
                    SystemType = table.Column<string>(type: "text", nullable: false),
                    DocumentNumber = table.Column<long>(type: "bigint", nullable: false),
                    InvoiceCounter = table.Column<long>(type: "bigint", nullable: false),
                    PreviousIrn = table.Column<string>(type: "text", nullable: true),
                    MorBaseUrl = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationMorSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrganizationMorSettings_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PaymentSettlements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    GrossAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PlatformFeeAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    NetMerchantAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    SettlementTarget = table.Column<int>(type: "integer", nullable: false),
                    SettlementTargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    BankAccountSnapshot = table.Column<string>(type: "text", nullable: true),
                    PayoutStatus = table.Column<int>(type: "integer", nullable: false),
                    PayoutReference = table.Column<string>(type: "text", nullable: true),
                    PayoutScheduledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PayoutCompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentSettlements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentSettlements_Payments_PaymentId",
                        column: x => x.PaymentId,
                        principalTable: "Payments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ChapaTxRef",
                table: "Payments",
                column: "ChapaTxRef",
                unique: true,
                filter: "\"ChapaTxRef\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ChapaWebhookEvents_EventId",
                table: "ChapaWebhookEvents",
                column: "EventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FiscalInvoices_Irn",
                table: "FiscalInvoices",
                column: "Irn",
                unique: true,
                filter: "\"Irn\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FiscalInvoices_OrderId",
                table: "FiscalInvoices",
                column: "OrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationMorSettings_OrganizationId",
                table: "OrganizationMorSettings",
                column: "OrganizationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSettlements_PaymentId",
                table: "PaymentSettlements",
                column: "PaymentId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChapaWebhookEvents");

            migrationBuilder.DropTable(
                name: "FiscalInvoices");

            migrationBuilder.DropTable(
                name: "OrganizationMorSettings");

            migrationBuilder.DropTable(
                name: "PaymentSettlements");

            migrationBuilder.DropIndex(
                name: "IX_Payments_ChapaTxRef",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ChapaCheckoutUrl",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ChapaReference",
                table: "Payments");
        }
    }
}
