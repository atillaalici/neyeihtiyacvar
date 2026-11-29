using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipOrderCampaignSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CampaignDiscountAmountSnapshot",
                table: "MembershipOrders",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CampaignDiscountPercentSnapshot",
                table: "MembershipOrders",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CampaignNameSnapshot",
                table: "MembershipOrders",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EffectiveAnnualPriceSnapshot",
                table: "MembershipOrders",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ListAnnualPriceSnapshot",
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
                name: "CampaignDiscountAmountSnapshot",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "CampaignDiscountPercentSnapshot",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "CampaignNameSnapshot",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "EffectiveAnnualPriceSnapshot",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "ListAnnualPriceSnapshot",
                table: "MembershipOrders");
        }
    }
}
