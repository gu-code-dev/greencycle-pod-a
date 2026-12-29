using GreenCycle.Application.Rewards;
using GreenCycle.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GreenCycle.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is missing.");

        services.AddDbContext<GreenCycleDbContext>(options =>
            options.UseSqlServer(connectionString));
        services.AddScoped<IRedemptionStore, RedemptionStore>();
        services.AddScoped<RedeemService>();
        return services;
    }
}