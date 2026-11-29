using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProviderMembershipPeriods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProviderMembershipPeriods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProviderMembershipId = table.Column<Guid>(type: "uuid", nullable: false),
                    MembershipOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AnnualPriceSnapshot = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    PaidAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    ServiceLimitSnapshot = table.Column<int>(type: "integer", nullable: false),
                    FeaturesSnapshotJson = table.Column<string>(type: "text", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AppliedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProviderMembershipPeriods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProviderMembershipPeriods_MembershipOrders_MembershipOrderId",
                        column: x => x.MembershipOrderId,
                        principalTable: "MembershipOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProviderMembershipPeriods_MembershipPlans_PlanId",
                        column: x => x.PlanId,
                        principalTable: "MembershipPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProviderMembershipPeriods_ProviderMemberships_ProviderMembe~",
                        column: x => x.ProviderMembershipId,
                        principalTable: "ProviderMemberships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProviderMembershipPeriods_AppliedAtUtc_StartsAtUtc",
                table: "ProviderMembershipPeriods",
                columns: new[] { "AppliedAtUtc", "StartsAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProviderMembershipPeriods_MembershipOrderId",
                table: "ProviderMembershipPeriods",
                column: "MembershipOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProviderMembershipPeriods_PlanId",
                table: "ProviderMembershipPeriods",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderMembershipPeriods_ProviderMembershipId_StartsAtUtc",
                table: "ProviderMembershipPeriods",
                columns: new[] { "ProviderMembershipId", "StartsAtUtc" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProviderMembershipPeriods");
        }
    }
}
