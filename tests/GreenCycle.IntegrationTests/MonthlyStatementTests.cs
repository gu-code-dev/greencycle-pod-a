using System.Data;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Xunit;

namespace GreenCycle.IntegrationTests;

public sealed class MonthlyStatementTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Sp_MonthlyStatement_ClosingBalance_Equals_SumOfLedgerEntries()
    {
        var configuration = factory.Services.GetRequiredService<IConfiguration>();
        var connectionString =
            configuration.GetConnectionString("Default")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? throw new InvalidOperationException("No SQL connection string available from ApiFactory or environment.");

        var zoneId = Guid.NewGuid();
        var householdId = Guid.NewGuid();
        var monthStart = new DateOnly(2026, 3, 1);

        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

        await using (var seedCmd = conn.CreateCommand())
        {
            seedCmd.Transaction = tx;
            seedCmd.CommandText = """
                INSERT INTO dbo.Zones (Id, Code, Name)
                VALUES (@zoneId, 'Z-TEST', N'Test Zone');

                INSERT INTO dbo.Households (Id, Name, ZoneId)
                VALUES (@householdId, N'Test Household', @zoneId);

                INSERT INTO dbo.LedgerEntries (Id, HouseholdId, Type, SignedPoints, Reason, CreatedAtUtc)
                VALUES
                    (@e1, @householdId, N'Credit', 120, N'Opening', '2026-02-15T00:00:00Z'),
                    (@e2, @householdId, N'Credit',  64, N'Pickup',  '2026-03-05T00:00:00Z'),
                    (@e3, @householdId, N'Debit',  -50, N'Redeem',  '2026-03-20T00:00:00Z');
                """;
            seedCmd.Parameters.AddWithValue("@zoneId", zoneId);
            seedCmd.Parameters.AddWithValue("@householdId", householdId);
            seedCmd.Parameters.AddWithValue("@e1", Guid.NewGuid());
            seedCmd.Parameters.AddWithValue("@e2", Guid.NewGuid());
            seedCmd.Parameters.AddWithValue("@e3", Guid.NewGuid());
            await seedCmd.ExecuteNonQueryAsync();
        }

        decimal expectedLedgerSum;
        await using (var sumCmd = conn.CreateCommand())
        {
            sumCmd.Transaction = tx;
            sumCmd.CommandText = """
                SELECT COALESCE(SUM(SignedPoints), 0)
                FROM dbo.LedgerEntries
                WHERE HouseholdId = @householdId
                  AND CreatedAtUtc < DATEADD(month, 1, @monthStart);
                """;
            sumCmd.Parameters.AddWithValue("@householdId", householdId);
            sumCmd.Parameters.Add("@monthStart", SqlDbType.Date).Value = monthStart.ToDateTime(TimeOnly.MinValue);
            var sumResult = await sumCmd.ExecuteScalarAsync();
            expectedLedgerSum = sumResult is null or DBNull ? 0m : Convert.ToDecimal(sumResult);
        }

        decimal closingBalance;
        await using (var procCmd = conn.CreateCommand())
        {
            procCmd.Transaction = tx;
            procCmd.CommandText = "dbo.sp_MonthlyStatement";
            procCmd.CommandType = CommandType.StoredProcedure;
            procCmd.Parameters.AddWithValue("@HouseholdId", householdId);
            procCmd.Parameters.Add("@Month", SqlDbType.Date).Value = monthStart.ToDateTime(TimeOnly.MinValue);

            await using var reader = await procCmd.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            var ordinal = reader.GetOrdinal("ClosingBalance");
            var rawValue = reader.GetValue(ordinal);
            closingBalance = rawValue is null or DBNull ? 0m : Convert.ToDecimal(rawValue);
        }

        await tx.RollbackAsync();

        Assert.Equal(expectedLedgerSum, closingBalance);
    }
}