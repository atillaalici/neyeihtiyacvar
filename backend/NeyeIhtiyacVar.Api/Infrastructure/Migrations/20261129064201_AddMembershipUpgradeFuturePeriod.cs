using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipUpgradeFuturePeriod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "UpgradeCurrentPayableAmount",
                table: "MembershipOrders",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UpgradeFuturePayableAmount",
                table: "MembershipOrders",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UpgradeFuturePeriodId",
                table: "MembershipOrders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UpgradeFuturePreviousPlanId",
                table: "MembershipOrders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UpgradeFuturePreviousPrice",
                table: "MembershipOrders",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UpgradeCurrentPayableAmount",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "UpgradeFuturePayableAmount",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "UpgradeFuturePeriodId",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "UpgradeFuturePreviousPlanId",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "UpgradeFuturePreviousPrice",
                table: "MembershipOrders");
        }
    }
}
