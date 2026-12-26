using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GreenCycle.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WasteCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PointsPerKg = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WasteCategories", x => x.Id);
                    table.CheckConstraint("CK_WasteCategories_PointsPerKg_NonNegative", "[PointsPerKg] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "Zones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Zones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Collectors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ZoneId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MaxStopsPerWindow = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Collectors", x => x.Id);
                    table.CheckConstraint("CK_Collectors_MaxStopsPerWindow_Positive", "[MaxStopsPerWindow] > 0");
                    table.ForeignKey(
                        name: "FK_Collectors_Zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "Zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Households",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ZoneId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Households", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Households_Zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "Zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CollectorWindows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CollectorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ZoneId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WindowDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    MaxStops = table.Column<int>(type: "int", nullable: false),
                    BookedStops = table.Column<int>(type: "int", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollectorWindows", x => x.Id);
                    table.CheckConstraint("CK_CollectorWindows_BookedStops_Range", "[BookedStops] >= 0 AND [BookedStops] <= [MaxStops]");
                    table.CheckConstraint("CK_CollectorWindows_MaxStops_Positive", "[MaxStops] > 0");
                    table.CheckConstraint("CK_CollectorWindows_TimeOrder", "[EndTime] > [StartTime]");
                    table.ForeignKey(
                        name: "FK_CollectorWindows_Collectors_CollectorId",
                        column: x => x.CollectorId,
                        principalTable: "Collectors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LedgerEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    SignedPoints = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LedgerEntries", x => x.Id);
                    table.CheckConstraint("CK_LedgerEntries_SignedPoints_NonZero", "[SignedPoints] <> 0");
                    table.ForeignKey(
                        name: "FK_LedgerEntries_Households_HouseholdId",
                        column: x => x.HouseholdId,
                        principalTable: "Households",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PickupRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ZoneId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CollectorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PickupDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    WindowEnd = table.Column<TimeOnly>(type: "time", nullable: false),
                    WindowStart = table.Column<TimeOnly>(type: "time", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PickupRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PickupRequests_Collectors_CollectorId",
                        column: x => x.CollectorId,
                        principalTable: "Collectors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PickupRequests_Households_HouseholdId",
                        column: x => x.HouseholdId,
                        principalTable: "Households",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PickupRequests_Zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "Zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PickupItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    WeightKg = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    PointsPerKgSnapshot = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PickupRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PickupItems", x => x.Id);
                    table.CheckConstraint("CK_PickupItems_PointsPerKg_NonNegative", "[PointsPerKgSnapshot] >= 0");
                    table.CheckConstraint("CK_PickupItems_WeightKg_Positive", "[WeightKg] > 0");
                    table.ForeignKey(
                        name: "FK_PickupItems_PickupRequests_PickupRequestId",
                        column: x => x.PickupRequestId,
                        principalTable: "PickupRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PickupItems_WasteCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "WasteCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "WasteCategories",
                columns: new[] { "Id", "IsActive", "Name", "PointsPerKg" },
                values: new object[,]
                {
                    { new Guid("22222222-2222-2222-2222-222222222201"), true, "Paper", 4.00m },
                    { new Guid("22222222-2222-2222-2222-222222222202"), true, "Plastic", 6.00m },
                    { new Guid("22222222-2222-2222-2222-222222222203"), true, "Metal", 10.00m }
                });

            migrationBuilder.InsertData(
                table: "Zones",
                columns: new[] { "Id", "Code", "Name" },
                values: new object[,]
                {
                    { new Guid("11111111-1111-1111-1111-111111111101"), "N01", "North Zone" },
                    { new Guid("11111111-1111-1111-1111-111111111102"), "S01", "South Zone" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Collectors_ZoneId",
                table: "Collectors",
                column: "ZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_CollectorWindows_CollectorId_WindowDate_StartTime_EndTime",
                table: "CollectorWindows",
                columns: new[] { "CollectorId", "WindowDate", "StartTime", "EndTime" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CollectorWindows_ZoneId_WindowDate",
                table: "CollectorWindows",
                columns: new[] { "ZoneId", "WindowDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Households_ZoneId",
                table: "Households",
                column: "ZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_HouseholdId_CreatedAtUtc",
                table: "LedgerEntries",
                columns: new[] { "HouseholdId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PickupItems_CategoryId",
                table: "PickupItems",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_PickupItems_PickupRequestId",
                table: "PickupItems",
                column: "PickupRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_PickupRequests_CollectorId",
                table: "PickupRequests",
                column: "CollectorId");

            migrationBuilder.CreateIndex(
                name: "IX_PickupRequests_HouseholdId",
                table: "PickupRequests",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_PickupRequests_ZoneId_PickupDate",
                table: "PickupRequests",
                columns: new[] { "ZoneId", "PickupDate" });

            migrationBuilder.CreateIndex(
                name: "IX_WasteCategories_Name",
                table: "WasteCategories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Zones_Code",
                table: "Zones",
                column: "Code",
                unique: true);

            migrationBuilder.Sql("""
                CREATE TRIGGER TR_LedgerEntries_Immutable
                ON [LedgerEntries]
                INSTEAD OF UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 50001, 'LedgerEntries is append-only; UPDATE and DELETE are not permitted.', 1;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID('TR_LedgerEntries_Immutable', 'TR') IS NOT NULL
                    DROP TRIGGER TR_LedgerEntries_Immutable;
                """);

            migrationBuilder.DropTable(
                name: "CollectorWindows");

            migrationBuilder.DropTable(
                name: "LedgerEntries");

            migrationBuilder.DropTable(
                name: "PickupItems");

            migrationBuilder.DropTable(
                name: "PickupRequests");

            migrationBuilder.DropTable(
                name: "WasteCategories");

            migrationBuilder.DropTable(
                name: "Collectors");

            migrationBuilder.DropTable(
                name: "Households");

            migrationBuilder.DropTable(
                name: "Zones");
        }
    }
}