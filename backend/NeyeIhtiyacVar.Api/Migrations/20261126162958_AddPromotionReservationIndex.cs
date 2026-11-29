using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPromotionReservationIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_MembershipOrders_OnePendingPerPromotion",
                table: "MembershipOrders",
                column: "PromotionCode",
                unique: true,
                filter: "\"Status\" = 'pending' AND \"PromotionCode\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MembershipOrders_OnePendingPerPromotion",
                table: "MembershipOrders");
        }
    }
}
