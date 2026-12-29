using Microsoft.EntityFrameworkCore;

namespace OrderFlow.Api.Data;

public static class DatabaseSetup
{
    public const string PostgreSql = "PostgreSql";
    public const string SqlServer = "SqlServer";

    /// <summary>
    /// Registers the database selected by <c>Database:Provider</c>. The rest of the application only uses
    /// <see cref="OrderFlowDbContext"/>. Invalid settings stop the application at startup.
    /// </summary>
    public static void AddOrderFlowDatabase(this WebApplicationBuilder builder)
    {
        var provider = builder.Configuration["Database:Provider"];
        switch (provider)
        {
            case PostgreSql:
                var postgreSql = GetRequiredConnectionString(builder.Configuration, "OrderFlow");
                builder.Services.AddDbContext<OrderFlowDbContext>(options => options.UseNpgsql(postgreSql));
                break;

            // Also used for Azure SQL Database.
            case SqlServer:
                var sqlServer = GetRequiredConnectionString(builder.Configuration, "OrderFlowSqlServer");
                builder.Services.AddDbContext<OrderFlowDbContext, SqlServerOrderFlowDbContext>(
                    options => options.UseSqlServer(sqlServer));
                break;

            default:
                throw new InvalidOperationException(
                    $"Database:Provider is '{provider}' but must be '{PostgreSql}' or '{SqlServer}'.");
        }
    }

    private static string GetRequiredConnectionString(IConfiguration configuration, string name)
    {
        var connectionString = configuration.GetConnectionString(name);
        return !string.IsNullOrWhiteSpace(connectionString)
            ? connectionString
            : throw new InvalidOperationException(
                $"Connection string 'ConnectionStrings:{name}' is missing. See README.md for how to set it with User Secrets.");
    }
}
