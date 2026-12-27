# Query Plans — GreenCycle (Issue #7)

- **Environment:** SQL Server 2022 (`greencycle-sqlserver-1`), database `GreenCycle`
- **Migrations:** `20261226065617_InitialCreate`, `20261227085317_AddTonnageViewsAndStatementProcs`
- **Data state:** `Zones = 2`, `WasteCategories = 3`, `Households = 0`, `PickupRequests = 0`, `PickupItems = 0`, `LedgerEntries = 0`

## 1. Monthly Statement Ledger Aggregation (`dbo.sp_MonthlyStatement` pattern)
- **Query:** `SELECT SUM(SignedPoints) FROM dbo.LedgerEntries WHERE HouseholdId = @HouseholdId AND CreatedAtUtc >= @MonthStart AND CreatedAtUtc < @NextMonthStart;`
- **Before / Current Plan:** `Clustered Index Scan` on `PK_LedgerEntries` (`Scan count 1`, `logical reads 0`, `elapsed ~3 ms`).
- **Index in place:** `IX_LedgerEntries_HouseholdId_CreatedAtUtc` on `(HouseholdId, CreatedAtUtc)` (no `INCLUDE (SignedPoints)`).
- **After / Index Seek status:** Not yet observed (table is empty; no covering-index migration added in this PR). Re-capture once seeded rows exist.

## 2. Zone Tonnage View (`dbo.vw_ZoneTonnage`)
- **Query:** `SELECT TOP 5 ZoneCode, CategoryName, MonthStart, TotalWeightKg, TotalTonnes FROM dbo.vw_ZoneTonnage;`
- **Plan:** `Compute Scalar` -> `Top (5)` -> `Stream Aggregate` -> `Nested Loops` (`Sort` + `Clustered Index Scan` on `PK_PickupItems`, `Clustered Index Seek`s on PKs of `PickupRequests`, `Zones`, `WasteCategories`).
