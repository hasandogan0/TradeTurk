using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TRadeTurk.Infrastructure.Migrations
{
    /// <summary>
    /// Replaces the SQL Server style bytea RowVersion columns with PostgreSQL's xmin system column.
    /// xmin exists on every table already, so nothing is added: the old columns are only dropped.
    /// </summary>
    public partial class UseXminConcurrencyToken : Migration
    {
        private static readonly string[] Tables =
        [
            "Assets", "AuditLogs", "Cards", "Orders", "PortfolioSnapshots",
            "RefreshTokens", "Transactions", "Users", "Wallets"
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var table in Tables)
            {
                migrationBuilder.DropColumn(name: "RowVersion", table: table);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in Tables)
            {
                migrationBuilder.AddColumn<byte[]>(
                    name: "RowVersion",
                    table: table,
                    type: "bytea",
                    rowVersion: true,
                    nullable: true);
            }
        }
    }
}
