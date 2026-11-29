using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Migrations
{
    /// <inheritdoc />
    public partial class ExtendPushOutboxForPaymentNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "ProviderApplicationId",
                table: "AdminApplicationPushOutbox",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "EventType",
                table: "AdminApplicationPushOutbox",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "provider_application");

            migrationBuilder.AddColumn<Guid>(
                name: "MembershipOrderId",
                table: "AdminApplicationPushOutbox",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdminApplicationPushOutbox_MembershipOrderId_PushSubscripti~",
                table: "AdminApplicationPushOutbox",
                columns: new[] { "MembershipOrderId", "PushSubscriptionId", "EventType" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_AdminApplicationPushOutbox_EventReference",
                table: "AdminApplicationPushOutbox",
                sql: "(\"EventType\" = 'provider_application'\n AND \"ProviderApplicationId\" IS NOT NULL\n AND \"MembershipOrderId\" IS NULL)\nOR\n(\"EventType\" = 'payment_reported'\n AND \"ProviderApplicationId\" IS NULL\n AND \"MembershipOrderId\" IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AdminApplicationPushOutbox_MembershipOrderId_PushSubscripti~",
                table: "AdminApplicationPushOutbox");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AdminApplicationPushOutbox_EventReference",
                table: "AdminApplicationPushOutbox");

            migrationBuilder.DropColumn(
                name: "EventType",
                table: "AdminApplicationPushOutbox");

            migrationBuilder.DropColumn(
                name: "MembershipOrderId",
                table: "AdminApplicationPushOutbox");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProviderApplicationId",
                table: "AdminApplicationPushOutbox",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
