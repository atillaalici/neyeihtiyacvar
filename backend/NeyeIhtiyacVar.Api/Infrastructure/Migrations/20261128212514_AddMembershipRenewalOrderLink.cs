using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipRenewalOrderLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RenewalMembershipId",
                table: "MembershipOrders",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MembershipOrders_RenewalMembershipId",
                table: "MembershipOrders",
                column: "RenewalMembershipId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MembershipOrders_RenewalMembershipId",
                table: "MembershipOrders");

            migrationBuilder.DropColumn(
                name: "RenewalMembershipId",
                table: "MembershipOrders");
        }
    }
}
