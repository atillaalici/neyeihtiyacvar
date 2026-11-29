using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipUpgradeSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "MembershipExpiresAtSnapshot",
                table: "MembershipOrders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "MembershipStartsAtSnapshot",
                table: "MembershipOrders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PreviousPlanId",
                table: "MembershipOrders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TargetAnnualPriceSnapshot",
                table: "MembershipOrders",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpgradeCalculatedAtUtc",
                table: "MembershipOrders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UpgradeCreditAmount",
                table: "MembershipOrders",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UpgradeMembershipId",
                table: "MembershipOrders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "UpgradeStartsNewPeriod",
                table: "MembershipOrders",
                type: "boolean",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MembershipOrders_UpgradeMembershipId",
                table: "MembershipOrders",
                column: "UpgradeMembershipId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MembershipOrders_UpgradeMembershipId",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "MembershipExpiresAtSnapshot",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "MembershipStartsAtSnapshot",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "PreviousPlanId",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "TargetAnnualPriceSnapshot",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "UpgradeCalculatedAtUtc",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "UpgradeCreditAmount",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "UpgradeMembershipId",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "UpgradeStartsNewPeriod",
                table: "MembershipOrders");
        }
    }
}
