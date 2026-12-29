using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Domain;

namespace OrderFlow.Api.Data;

/// <summary>
/// The context used for SQL Server and Azure SQL Database. EF Core keeps one set of migrations per context type,
/// so this class is also what separates the SQL Server migrations from the PostgreSQL ones.
/// </summary>
public class SqlServerOrderFlowDbContext(DbContextOptions<SqlServerOrderFlowDbContext> options)
    : OrderFlowDbContext(options)
{
    // SQL Server ignores case by default. Slugs are compared exactly, as in PostgreSQL and MenuSeeder.
    private const string CaseSensitive = "Latin1_General_100_BIN2";

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Order>().Property(o => o.Id).UseIdentityColumn(seed: 1001);
        builder.Entity<MenuCategory>().Property(c => c.Slug).UseCollation(CaseSensitive);
        builder.Entity<Product>().Property(p => p.Slug).UseCollation(CaseSensitive);
    }
}
