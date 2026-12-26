using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GreenCycle.Infrastructure.Persistence;

public sealed class GreenCycleDbContextFactory : IDesignTimeDbContextFactory<GreenCycleDbContext>
{
    public GreenCycleDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost,1433;Database=GreenCycle;User Id=sa;Password=Your_password123!;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<GreenCycleDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new GreenCycleDbContext(optionsBuilder.Options);
    }
}