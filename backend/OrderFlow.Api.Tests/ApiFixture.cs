using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Api.Data;
using OrderFlow.Api.Endpoints;
using OrderFlow.Api.Security;
using Testcontainers.PostgreSql;

namespace OrderFlow.Api.Tests;

/// <summary>Runs the real application against a throwaway PostgreSQL container.</summary>
public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string StaffUsername = "test-staff";

    // Generated per test run, so no password is stored in the repository.
    public static readonly string StaffPassword = Guid.NewGuid().ToString("N");

    public const string FrontendHtml = "<!doctype html><title>Test frontend</title>";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    // Stands in for the built frontend, so the tests do not need Node.js.
    private readonly DirectoryInfo _webRoot = Directory.CreateTempSubdirectory("orderflow-tests-");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseWebRoot(_webRoot.FullName);
        builder.UseSetting("ConnectionStrings:OrderFlow", _postgres.GetConnectionString());
        builder.UseSetting("RateLimiting:LoginPerMinute", "1000");
        builder.UseSetting("RateLimiting:OrdersPerMinute", "1000");
    }

    public async Task InitializeAsync()
    {
        await File.WriteAllTextAsync(Path.Combine(_webRoot.FullName, "index.html"), FrontendHtml);
        await _postgres.StartAsync();
        await using var scope = Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var result = await users.CreateAsync(new IdentityUser(StaffUsername), StaffPassword);
        Assert.True(result.Succeeded);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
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
