# Query Plans - GreenCycle (Issue #7)

- Environment: SQL Server 2022 (`greencycle-sqlserver-1`), database `GreenCycle`
- Data state: Seeded `Households`, `PickupRequests` (`Completed` and `Pending`), `PickupItems`, and `LedgerEntries` rows.
- `vw_ZoneTonnage` verified: only `Completed` pickup (`12.500` kg / `0.012500` tonnes) returned; `Pending` (`99.000` kg) excluded.

## Monthly Statement Ledger Aggregation
- Query: `SELECT SUM(SignedPoints) FROM dbo.LedgerEntries WHERE HouseholdId = @HouseholdId AND CreatedAtUtc >= @MonthStart AND CreatedAtUtc < @NextMonthStart;`
- Observed plan: `Clustered Index Scan` on `PK_LedgerEntries` with residual predicates on `HouseholdId` and `CreatedAtUtc` (small seeded row count and `IX_LedgerEntries_HouseholdId_CreatedAtUtc` does not `INCLUDE (SignedPoints)`, so SQL Server did not select an `Index Seek` yet).
