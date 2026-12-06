using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TRadeTurk.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class StoreOnlyCardLast4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Keep the last four digits of existing cards, then drop the full card number (PCI-DSS: no PAN at rest).
            migrationBuilder.AddColumn<string>(
                name: "CardLast4",
                table: "Cards",
                type: "character(4)",
                fixedLength: true,
                maxLength: 4,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("UPDATE \"Cards\" SET \"CardLast4\" = RIGHT(\"CardNumber\", 4);");

            migrationBuilder.DropColumn(
                name: "CardNumber",
                table: "Cards");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CardLast4",
                table: "Cards");

            // The full card number cannot be restored; the column comes back empty.
            migrationBuilder.AddColumn<string>(
                name: "CardNumber",
                table: "Cards",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");
        }
    }
}
