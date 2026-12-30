using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GreenCycle.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Cover_LedgerStatement_Index : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LedgerEntries_HouseholdId_CreatedAtUtc",
                table: "LedgerEntries");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_HouseholdId_CreatedAtUtc",
                table: "LedgerEntries",
                columns: new[] { "HouseholdId", "CreatedAtUtc" })
                .Annotation("SqlServer:Include", new[] { "SignedPoints" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LedgerEntries_HouseholdId_CreatedAtUtc",
                table: "LedgerEntries");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_HouseholdId_CreatedAtUtc",
                table: "LedgerEntries",
                columns: new[] { "HouseholdId", "CreatedAtUtc" });
        }
    }
}