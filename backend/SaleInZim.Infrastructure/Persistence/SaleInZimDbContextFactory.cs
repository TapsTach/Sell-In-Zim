using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SaleInZim.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for `dotnet ef migrations` — at design time there is no Aspire-provided
/// connection string, so a dummy one is used. Migrations never run against this connection.
/// </summary>
public sealed class SaleInZimDbContextFactory : IDesignTimeDbContextFactory<SaleInZimDbContext>
{
    public SaleInZimDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SaleInZimDbContext>()
            .UseMySql(
                "Server=localhost;Database=saleinzimdb;User=root;Password=design-time-only",
                MySqlServerVersion.LatestSupportedServerVersion)
            .Options;

        return new SaleInZimDbContext(options);
    }
}
