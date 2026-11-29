using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Migrations
{
    /// <inheritdoc />
    public partial class ExtendEmailOutboxForMembershipNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "NeedRequestId",
                table: "EmailOutbox",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "EventType",
                table: "EmailOutbox",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "job_opportunity");

            migrationBuilder.AddColumn<Guid>(
                name: "MembershipOrderId",
                table: "EmailOutbox",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProviderId",
                table: "EmailOutbox",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmailOutbox_MembershipOrderId_RecipientUserId_EventType",
                table: "EmailOutbox",
                columns: new[] { "MembershipOrderId", "RecipientUserId", "EventType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmailOutbox_ProviderId_EventType",
                table: "EmailOutbox",
                columns: new[] { "ProviderId", "EventType" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_EmailOutbox_EventReference",
                table: "EmailOutbox",
                sql: "(\"EventType\" = 'job_opportunity' AND \"NeedRequestId\" IS NOT NULL AND \"MembershipOrderId\" IS NULL AND \"ProviderId\" IS NULL)\nOR\n(\"EventType\" = 'payment_reported' AND \"MembershipOrderId\" IS NOT NULL AND \"NeedRequestId\" IS NULL AND \"ProviderId\" IS NULL)\nOR\n(\"EventType\" = 'provider_welcome' AND \"ProviderId\" IS NOT NULL AND \"NeedRequestId\" IS NULL AND \"MembershipOrderId\" IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EmailOutbox_MembershipOrderId_RecipientUserId_EventType",
                table: "EmailOutbox");

            migrationBuilder.DropIndex(
                name: "IX_EmailOutbox_ProviderId_EventType",
                table: "EmailOutbox");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EmailOutbox_EventReference",
                table: "EmailOutbox");

            migrationBuilder.DropColumn(
                name: "EventType",
                table: "EmailOutbox");

            migrationBuilder.DropColumn(
                name: "MembershipOrderId",
                table: "EmailOutbox");

            migrationBuilder.DropColumn(
                name: "ProviderId",
                table: "EmailOutbox");

            migrationBuilder.AlterColumn<Guid>(
                name: "NeedRequestId",
                table: "EmailOutbox",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
