using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountingAndBankTransfer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BankAccountSnapshotJson",
                table: "MembershipOrders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BillingSnapshotJson",
                table: "MembershipOrders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaymentReportedAtUtc",
                table: "MembershipOrders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentReviewNote",
                table: "MembershipOrders",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaymentReviewedAtUtc",
                table: "MembershipOrders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PaymentReviewedByUserId",
                table: "MembershipOrders",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BankAccountSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BankName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    AccountHolder = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Iban = table.Column<string>(type: "character varying(34)", maxLength: 34, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankAccountSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Invoices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MembershipOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    InvoiceType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    InvoiceNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    InvoiceDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    BillingSnapshotJson = table.Column<string>(type: "text", nullable: false),
                    NetAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    VatRate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    VatAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    TotalAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    InvoiceProvider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ExternalInvoiceId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Ettn = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: true),
                    IssuedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IssuedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invoices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Invoices_MembershipOrders_MembershipOrderId",
                        column: x => x.MembershipOrderId,
                        principalTable: "MembershipOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BankAccountSettings_IsActive",
                table: "BankAccountSettings",
                column: "IsActive",
                unique: true,
                filter: "\"IsActive\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_Ettn",
                table: "Invoices",
                column: "Ettn",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_InvoiceNumber",
                table: "Invoices",
                column: "InvoiceNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_InvoiceProvider_ExternalInvoiceId",
                table: "Invoices",
                columns: new[] { "InvoiceProvider", "ExternalInvoiceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_MembershipOrderId",
                table: "Invoices",
                column: "MembershipOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_Status_CreatedAtUtc",
                table: "Invoices",
                columns: new[] { "Status", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BankAccountSettings");

            migrationBuilder.DropTable(
                name: "Invoices");

            migrationBuilder.DropColumn(
                name: "BankAccountSnapshotJson",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "BillingSnapshotJson",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "PaymentReportedAtUtc",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "PaymentReviewNote",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "PaymentReviewedAtUtc",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "PaymentReviewedByUserId",
                table: "MembershipOrders");
        }
    }
}
