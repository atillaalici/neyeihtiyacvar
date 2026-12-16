using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeyeIhtiyacVar.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipWorkLimit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "WorkLimit",
                table: "MembershipPlans",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "MembershipPlans"
                SET "WorkLimit" = CASE
                    WHEN LOWER(TRIM("Code")) = 'kobi' THEN 3
                    WHEN LOWER(TRIM("Code")) = 'avantaj' THEN 5
                    WHEN LOWER(TRIM("Code")) = 'profesyonel' THEN NULL
                    WHEN "ServiceLimit" = 5 THEN 5
                    WHEN "ServiceLimit" = 12 THEN NULL
                    ELSE 3
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WorkLimit",
                table: "MembershipPlans");
        }
    }
}
