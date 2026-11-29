using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipPlanCampaignSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CampaignDiscountPercent",
                table: "MembershipPlans",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "CampaignEnabled",
                table: "MembershipPlans",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "CampaignEndsAtUtc",
                table: "MembershipPlans",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CampaignName",
                table: "MembershipPlans",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CampaignStartsAtUtc",
                table: "MembershipPlans",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CampaignDiscountPercent",
                table: "MembershipPlans");

            migrationBuilder.DropColumn(
                name: "CampaignEnabled",
                table: "MembershipPlans");

            migrationBuilder.DropColumn(
                name: "CampaignEndsAtUtc",
                table: "MembershipPlans");

            migrationBuilder.DropColumn(
                name: "CampaignName",
                table: "MembershipPlans");

            migrationBuilder.DropColumn(
                name: "CampaignStartsAtUtc",
                table: "MembershipPlans");
        }
    }
}
