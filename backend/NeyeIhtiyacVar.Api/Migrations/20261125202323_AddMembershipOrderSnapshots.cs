using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipOrderSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PlanCodeSnapshot",
                table: "MembershipOrders",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlanNameSnapshot",
                table: "MembershipOrders",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ServiceLimitSnapshot",
                table: "MembershipOrders",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MembershipOrderId",
                table: "LegalAcceptances",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LegalAcceptances_MembershipOrderId_DocumentCode",
                table: "LegalAcceptances",
                columns: new[] { "MembershipOrderId", "DocumentCode" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_LegalAcceptances_MembershipOrders_MembershipOrderId",
                table: "LegalAcceptances",
                column: "MembershipOrderId",
                principalTable: "MembershipOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LegalAcceptances_MembershipOrders_MembershipOrderId",
                table: "LegalAcceptances");

            migrationBuilder.DropIndex(
                name: "IX_LegalAcceptances_MembershipOrderId_DocumentCode",
                table: "LegalAcceptances");

            migrationBuilder.DropColumn(
                name: "PlanCodeSnapshot",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "PlanNameSnapshot",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "ServiceLimitSnapshot",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "MembershipOrderId",
                table: "LegalAcceptances");
        }
    }
}
