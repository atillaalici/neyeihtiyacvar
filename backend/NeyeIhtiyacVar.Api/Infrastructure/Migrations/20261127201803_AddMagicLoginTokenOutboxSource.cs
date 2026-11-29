using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMagicLoginTokenOutboxSource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SourceOutboxId",
                table: "MagicLoginTokens",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceOutboxType",
                table: "MagicLoginTokens",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MagicLoginTokens_SourceOutboxType_SourceOutboxId",
                table: "MagicLoginTokens",
                columns: new[] { "SourceOutboxType", "SourceOutboxId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MagicLoginTokens_SourceOutboxType_SourceOutboxId",
                table: "MagicLoginTokens");

            migrationBuilder.DropColumn(
                name: "SourceOutboxId",
                table: "MagicLoginTokens");

            migrationBuilder.DropColumn(
                name: "SourceOutboxType",
                table: "MagicLoginTokens");
        }
    }
}
