using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipOrderExpiryEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_EmailOutbox_EventReference",
                table: "EmailOutbox");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EmailOutbox_EventReference",
                table: "EmailOutbox",
                sql: "(\"EventType\" = 'job_opportunity' AND \"NeedRequestId\" IS NOT NULL AND \"MembershipOrderId\" IS NULL AND \"ProviderId\" IS NULL AND \"ProviderMembershipId\" IS NULL AND \"MembershipExpiresAtSnapshot\" IS NULL)\nOR\n(\"EventType\" IN ('payment_reported', 'membership_order_expired') AND \"MembershipOrderId\" IS NOT NULL AND \"NeedRequestId\" IS NULL AND \"ProviderId\" IS NULL AND \"ProviderMembershipId\" IS NULL AND \"MembershipExpiresAtSnapshot\" IS NULL)\nOR\n(\"EventType\" = 'provider_welcome' AND \"ProviderId\" IS NOT NULL AND \"NeedRequestId\" IS NULL AND \"MembershipOrderId\" IS NULL AND \"ProviderMembershipId\" IS NULL AND \"MembershipExpiresAtSnapshot\" IS NULL)\nOR\n(\"EventType\" IN ('membership_reminder_15', 'membership_reminder_7', 'membership_reminder_1') AND \"ProviderMembershipId\" IS NOT NULL AND \"MembershipExpiresAtSnapshot\" IS NOT NULL AND \"NeedRequestId\" IS NULL AND \"MembershipOrderId\" IS NULL AND \"ProviderId\" IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_EmailOutbox_EventReference",
                table: "EmailOutbox");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EmailOutbox_EventReference",
                table: "EmailOutbox",
                sql: "(\"EventType\" = 'job_opportunity' AND \"NeedRequestId\" IS NOT NULL AND \"MembershipOrderId\" IS NULL AND \"ProviderId\" IS NULL AND \"ProviderMembershipId\" IS NULL AND \"MembershipExpiresAtSnapshot\" IS NULL)\nOR\n(\"EventType\" = 'payment_reported' AND \"MembershipOrderId\" IS NOT NULL AND \"NeedRequestId\" IS NULL AND \"ProviderId\" IS NULL AND \"ProviderMembershipId\" IS NULL AND \"MembershipExpiresAtSnapshot\" IS NULL)\nOR\n(\"EventType\" = 'provider_welcome' AND \"ProviderId\" IS NOT NULL AND \"NeedRequestId\" IS NULL AND \"MembershipOrderId\" IS NULL AND \"ProviderMembershipId\" IS NULL AND \"MembershipExpiresAtSnapshot\" IS NULL)\nOR\n(\"EventType\" IN ('membership_reminder_15', 'membership_reminder_7', 'membership_reminder_1') AND \"ProviderMembershipId\" IS NOT NULL AND \"MembershipExpiresAtSnapshot\" IS NOT NULL AND \"NeedRequestId\" IS NULL AND \"MembershipOrderId\" IS NULL AND \"ProviderId\" IS NULL)");
        }
    }
}
