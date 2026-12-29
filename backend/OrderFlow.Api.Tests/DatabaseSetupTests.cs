using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Api.Data;

namespace OrderFlow.Api.Tests;

/// <summary>Tests the choice of database from configuration. No database is contacted.</summary>
public class DatabaseSetupTests
{
    private static WebApplicationBuilder Builder(params (string Key, string? Value)[] settings)
    {
        // An empty builder ignores appsettings.json, environment variables and User Secrets.
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        foreach (var (key, value) in settings)
        {
            builder.Configuration[key] = value;
        }

        return builder;
    }

    [Theory]
    [InlineData("PostgreSql", "OrderFlow", "Host=example", typeof(OrderFlowDbContext), "Npgsql.EntityFrameworkCore.PostgreSQL")]
    [InlineData("SqlServer", "OrderFlowSqlServer", "Server=example", typeof(SqlServerOrderFlowDbContext), "Microsoft.EntityFrameworkCore.SqlServer")]
    public void Provider_setting_selects_the_database(
        string provider, string connectionName, string connectionString, Type contextType, string efProvider)
    {
        var builder = Builder(("Database:Provider", provider), ($"ConnectionStrings:{connectionName}", connectionString));
        builder.AddOrderFlowDatabase();

        using var services = builder.Services.BuildServiceProvider();
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderFlowDbContext>();

        Assert.IsType(contextType, db);
        Assert.Equal(efProvider, db.Database.ProviderName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("MySql")]
    public void Missing_or_unknown_provider_is_rejected(string? provider)
    {
        var builder = Builder(("Database:Provider", provider), ("ConnectionStrings:OrderFlow", "Host=example"));

        var error = Assert.Throws<InvalidOperationException>(builder.AddOrderFlowDatabase);

        Assert.Contains("Database:Provider", error.Message);
    }

    [Theory]
    [InlineData("PostgreSql", "ConnectionStrings:OrderFlow'")]
    [InlineData("SqlServer", "ConnectionStrings:OrderFlowSqlServer'")]
    public void Missing_connection_string_is_rejected(string provider, string expectedInMessage)
    {
        var builder = Builder(("Database:Provider", provider));

        var error = Assert.Throws<InvalidOperationException>(builder.AddOrderFlowDatabase);

        Assert.Contains(expectedInMessage, error.Message);
    }
}
