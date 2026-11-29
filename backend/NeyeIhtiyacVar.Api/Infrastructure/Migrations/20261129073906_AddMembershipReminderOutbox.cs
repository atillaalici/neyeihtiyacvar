using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipReminderOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_EmailOutbox_EventReference",
                table: "EmailOutbox");

            migrationBuilder.AddColumn<DateTime>(
                name: "MembershipExpiresAtSnapshot",
                table: "EmailOutbox",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProviderMembershipId",
                table: "EmailOutbox",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmailOutbox_ProviderMembershipId_MembershipExpiresAtSnapsho~",
                table: "EmailOutbox",
                columns: new[] { "ProviderMembershipId", "MembershipExpiresAtSnapshot", "EventType" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_EmailOutbox_EventReference",
                table: "EmailOutbox",
                sql: "(\"EventType\" = 'job_opportunity' AND \"NeedRequestId\" IS NOT NULL AND \"MembershipOrderId\" IS NULL AND \"ProviderId\" IS NULL AND \"ProviderMembershipId\" IS NULL AND \"MembershipExpiresAtSnapshot\" IS NULL)\nOR\n(\"EventType\" = 'payment_reported' AND \"MembershipOrderId\" IS NOT NULL AND \"NeedRequestId\" IS NULL AND \"ProviderId\" IS NULL AND \"ProviderMembershipId\" IS NULL AND \"MembershipExpiresAtSnapshot\" IS NULL)\nOR\n(\"EventType\" = 'provider_welcome' AND \"ProviderId\" IS NOT NULL AND \"NeedRequestId\" IS NULL AND \"MembershipOrderId\" IS NULL AND \"ProviderMembershipId\" IS NULL AND \"MembershipExpiresAtSnapshot\" IS NULL)\nOR\n(\"EventType\" IN ('membership_reminder_15', 'membership_reminder_7', 'membership_reminder_1') AND \"ProviderMembershipId\" IS NOT NULL AND \"MembershipExpiresAtSnapshot\" IS NOT NULL AND \"NeedRequestId\" IS NULL AND \"MembershipOrderId\" IS NULL AND \"ProviderId\" IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EmailOutbox_ProviderMembershipId_MembershipExpiresAtSnapsho~",
                table: "EmailOutbox");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EmailOutbox_EventReference",
                table: "EmailOutbox");

            migrationBuilder.DropColumn(
                name: "MembershipExpiresAtSnapshot",
                table: "EmailOutbox");

            migrationBuilder.DropColumn(
                name: "ProviderMembershipId",
                table: "EmailOutbox");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EmailOutbox_EventReference",
                table: "EmailOutbox",
                sql: "(\"EventType\" = 'job_opportunity' AND \"NeedRequestId\" IS NOT NULL AND \"MembershipOrderId\" IS NULL AND \"ProviderId\" IS NULL)\nOR\n(\"EventType\" = 'payment_reported' AND \"MembershipOrderId\" IS NOT NULL AND \"NeedRequestId\" IS NULL AND \"ProviderId\" IS NULL)\nOR\n(\"EventType\" = 'provider_welcome' AND \"ProviderId\" IS NOT NULL AND \"NeedRequestId\" IS NULL AND \"MembershipOrderId\" IS NULL)");
        }
    }
}
