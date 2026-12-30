# Query Plans - GreenCycle (Issue #7)

- Environment: SQL Server 2022 (`greencycle-sqlserver-1`), database `GreenCycle`
- Data state: Seeded `Households`, `PickupRequests` (`Completed` and `Pending`), `PickupItems`, and `LedgerEntries` rows.
- `vw_ZoneTonnage` verified: only `Completed` pickup (`12.500` kg / `0.012500` tonnes) returned; `Pending` (`99.000` kg) excluded.

## Monthly Statement Ledger Aggregation
- Query: `SELECT SUM(SignedPoints) FROM dbo.LedgerEntries WHERE HouseholdId = @HouseholdId AND CreatedAtUtc >= @MonthStart AND CreatedAtUtc < @NextMonthStart;`
- Observed plan: `Clustered Index Scan` on `PK_LedgerEntries` with residual predicates on `HouseholdId` and `CreatedAtUtc` (small seeded row count and `IX_LedgerEntries_HouseholdId_CreatedAtUtc` does not `INCLUDE (SignedPoints)`, so SQL Server did not select an `Index Seek` yet).

## After covering index (Cover_LedgerStatement_Index)
IX_LedgerEntries_HouseholdId_CreatedAtUtc now includes SignedPoints.

```text
StmtText                                                                                                                                                                      
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
SELECT SUM(SignedPoints) FROM dbo.LedgerEntries WHERE HouseholdId = '00000000-0000-0000-0000-000000000001' AND CreatedAtUtc >= '2026-03-01' AND CreatedAtUtc < '2026-04-01';  

(1 rows affected)
StmtText                                                                                                                                                                                                                                                                                                                                                                                                                                     
---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
  |--Compute Scalar(DEFINE:([Expr1002]=CASE WHEN [Expr1006]=(0) THEN NULL ELSE [Expr1007] END))                                                                                                                                                                                                                                                                                                                                              
       |--Stream Aggregate(DEFINE:([Expr1006]=Count(*), [Expr1007]=SUM([GreenCycle].[dbo].[LedgerEntries].[SignedPoints])))                                                                                                                                                                                                                                                                                                                  
            |--Index Seek(OBJECT:([GreenCycle].[dbo].[LedgerEntries].[IX_LedgerEntries_HouseholdId_CreatedAtUtc]), SEEK:([GreenCycle].[dbo].[LedgerEntries].[HouseholdId]=CONVERT_IMPLICIT(uniqueidentifier,[@1],0) AND [GreenCycle].[dbo].[LedgerEntries].[CreatedAtUtc] >= CONVERT_IMPLICIT(datetimeoffset(7),[@2],0) AND [GreenCycle].[dbo].[LedgerEntries].[CreatedAtUtc] < CONVERT_IMPLICIT(datetimeoffset(7),[@3],0)) ORDERED FORWARD) 

(3 rows affected)
```
