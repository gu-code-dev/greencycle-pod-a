using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GreenCycle.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Fix_VwZoneTonnage_CompletedOnly : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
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
                WHERE pr.Status = 'Completed'
                GROUP BY
                    z.Id,
                    z.Code,
                    z.Name,
                    wc.Id,
                    wc.Name,
                    DATEFROMPARTS(YEAR(pr.PickupDate), MONTH(pr.PickupDate), 1);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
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
                """);
        }
    }
}