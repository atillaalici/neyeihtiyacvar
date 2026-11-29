using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipFeaturesSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FeaturesSnapshotJson",
                table: "ProviderMemberships",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FeaturesSnapshotJson",
                table: "MembershipOrders",
                type: "text",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "ProviderMemberships" AS m
                SET "FeaturesSnapshotJson" = jsonb_build_object(
                    'MapVisibility', p."MapVisibility",
                    'PhotoEnabled', p."PhotoEnabled",
                    'VideoEnabled', p."VideoEnabled",
                    'FeaturedBadgeEnabled', p."FeaturedBadgeEnabled",
                    'SearchPriorityEnabled', p."SearchPriorityEnabled",
                    'AdvancedStatisticsEnabled', p."AdvancedStatisticsEnabled",
                    'CatalogCampaignEnabled', p."CatalogCampaignEnabled",
                    'PrioritySupportEnabled', p."PrioritySupportEnabled"
                )::text
                FROM "MembershipPlans" AS p
                WHERE m."PlanId" = p."Id"
                  AND m."FeaturesSnapshotJson" IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FeaturesSnapshotJson",
                table: "ProviderMemberships");

            migrationBuilder.DropColumn(
                name: "FeaturesSnapshotJson",
                table: "MembershipOrders");
        }
    }
}
