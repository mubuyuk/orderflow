using System.Net.Http.Json;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Api.Data;
using OrderFlow.Api.Domain;
using OrderFlow.Api.Endpoints;
using OrderFlow.Api.Security;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

namespace OrderFlow.Api.Tests;

/// <summary>
/// Runs the real application against a throwaway database container. The environment variable TEST_DATABASE
/// selects PostgreSql (default) or SqlServer, so the same tests run against both.
/// </summary>
public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static readonly string DatabaseProvider =
        Environment.GetEnvironmentVariable("TEST_DATABASE") is { Length: > 0 } value ? value : DatabaseSetup.PostgreSql;

    public const string StaffUsername = "test-staff";

    // Generated per test run, so no password is stored in the repository.
    public static readonly string StaffPassword = Guid.NewGuid().ToString("N");

    public const string FrontendHtml = "<!doctype html><title>Test frontend</title>";

    public const string FirstOrderSlug = "margherita";

    /// <summary>The number of the very first order in the empty database.</summary>
    public int FirstOrderNumber { get; private set; }

    private readonly DockerContainer _database = DatabaseProvider switch
    {
        DatabaseSetup.PostgreSql => new PostgreSqlBuilder("postgres:17-alpine").Build(),
        DatabaseSetup.SqlServer => new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-CU11-ubuntu-24.04").Build(),
        _ => throw new InvalidOperationException($"TEST_DATABASE is '{DatabaseProvider}' but must be PostgreSql or SqlServer.")
    };

    // Stands in for the built frontend, so the tests do not need Node.js.
    private readonly DirectoryInfo _webRoot = Directory.CreateTempSubdirectory("orderflow-tests-");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseWebRoot(_webRoot.FullName);
        builder.UseSetting("Database:Provider", DatabaseProvider);
        if (_database is MsSqlContainer sqlServer)
        {
            // The container only has system databases. The migrations create this one.
            var connection = new SqlConnectionStringBuilder(sqlServer.GetConnectionString()) { InitialCatalog = "orderflow" };
            builder.UseSetting("ConnectionStrings:OrderFlowSqlServer", connection.ConnectionString);
        }
        else
        {
            builder.UseSetting("ConnectionStrings:OrderFlow", ((PostgreSqlContainer)_database).GetConnectionString());
        }

        builder.UseSetting("RateLimiting:LoginPerMinute", "1000");
        builder.UseSetting("RateLimiting:OrdersPerMinute", "1000");
    }

    public async Task InitializeAsync()
    {
        await File.WriteAllTextAsync(Path.Combine(_webRoot.FullName, "index.html"), FrontendHtml);
        await _database.StartAsync();
        await using var scope = Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var result = await users.CreateAsync(new IdentityUser(StaffUsername), StaffPassword);
        Assert.True(result.Succeeded);

        var db = scope.ServiceProvider.GetRequiredService<OrderFlowDbContext>();
        var product = await db.Products.SingleAsync(p => p.Slug == FirstOrderSlug);
        var order = Order.Create("Test Testsson", "070-174 06 05", [(product, 1)], DateTimeOffset.UtcNow);
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        FirstOrderNumber = order.Id;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
        _webRoot.Delete(recursive: true);
    }

    public async Task<T> QueryAsync<T>(Func<OrderFlowDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<OrderFlowDbContext>());
    }

    public async Task<HttpClient> CreateStaffClientAsync()
    {
        var client = CreateClient();
        var response = await PostWithCsrfAsync(client, "/api/auth/login", new LoginRequest(StaffUsername, StaffPassword));
        response.EnsureSuccessStatusCode();
        return client;
    }

    public static async Task<HttpResponseMessage> PostWithCsrfAsync(HttpClient client, string url, object? body = null)
    {
        var csrf = await client.GetFromJsonAsync<CsrfTokenResponse>("/api/auth/csrf-token");
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add(AntiforgeryFilter.HeaderName, csrf!.Token);
        request.Content = body is null ? null : JsonContent.Create(body);
        return await client.SendAsync(request);
    }
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Api";
}
