using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GreenCycle.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTonnageViewsAndStatementProcs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
CREATE OR ALTER FUNCTION dbo.fn_PointsFor
(
    @CategoryId uniqueidentifier,
    @Kg decimal(18, 3)
)
RETURNS int
AS
BEGIN
    DECLARE @PointsPerKg decimal(18, 2);

    SELECT @PointsPerKg = PointsPerKg
    FROM dbo.WasteCategories
    WHERE Id = @CategoryId;

    IF @PointsPerKg IS NULL OR @Kg IS NULL OR @Kg <= 0
        RETURN 0;

    RETURN CAST(ROUND(@Kg * @PointsPerKg, 0) AS int);
END;
");

            migrationBuilder.Sql(@"
CREATE OR ALTER VIEW dbo.vw_ZoneTonnage
AS
SELECT
    z.Id AS ZoneId,
    z.Code AS ZoneCode,
    z.Name AS ZoneName,
    wc.Id AS CategoryId,
    wc.Name AS CategoryName,
    DATEFROMPARTS(YEAR(pr.PickupDate), MONTH(pr.PickupDate), 1) AS MonthStart,
    SUM(pi.WeightKg) AS TotalWeightKg,
    CAST(SUM(pi.WeightKg) / 1000.0 AS decimal(18, 6)) AS TotalTonnes
FROM dbo.PickupRequests AS pr
INNER JOIN dbo.Zones AS z
    ON z.Id = pr.ZoneId
INNER JOIN dbo.PickupItems AS pi
    ON pi.PickupRequestId = pr.Id
INNER JOIN dbo.WasteCategories AS wc
    ON wc.Id = pi.CategoryId
GROUP BY
    z.Id,
    z.Code,
    z.Name,
    wc.Id,
    wc.Name,
    DATEFROMPARTS(YEAR(pr.PickupDate), MONTH(pr.PickupDate), 1);
");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_MonthlyStatement
    @HouseholdId uniqueidentifier,
    @Month date
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @MonthStart date = DATEFROMPARTS(YEAR(@Month), MONTH(@Month), 1);
    DECLARE @NextMonthStart date = DATEADD(MONTH, 1, @MonthStart);

    DECLARE @OpeningBalance int = ISNULL((
        SELECT SUM(le.SignedPoints)
        FROM dbo.LedgerEntries AS le
        WHERE le.HouseholdId = @HouseholdId
          AND le.CreatedAtUtc < @MonthStart
    ), 0);

    DECLARE @Credits int = ISNULL((
        SELECT SUM(le.SignedPoints)
        FROM dbo.LedgerEntries AS le
        WHERE le.HouseholdId = @HouseholdId
          AND le.CreatedAtUtc >= @MonthStart
          AND le.CreatedAtUtc < @NextMonthStart
          AND le.SignedPoints > 0
    ), 0);

    DECLARE @DebitsAbs int = ISNULL((
        SELECT SUM(ABS(le.SignedPoints))
        FROM dbo.LedgerEntries AS le
        WHERE le.HouseholdId = @HouseholdId
          AND le.CreatedAtUtc >= @MonthStart
          AND le.CreatedAtUtc < @NextMonthStart
          AND le.SignedPoints < 0
    ), 0);

    SELECT
        @HouseholdId AS HouseholdId,
        @MonthStart AS StatementMonth,
        @OpeningBalance AS OpeningBalance,
        @Credits AS Credits,
        @DebitsAbs AS Debits,
        (@OpeningBalance + @Credits - @DebitsAbs) AS ClosingBalance;
END;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_MonthlyStatement;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.vw_ZoneTonnage;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS dbo.fn_PointsFor;");
        }
    }
}