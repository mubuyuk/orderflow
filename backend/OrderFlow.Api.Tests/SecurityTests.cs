using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using OrderFlow.Api.Endpoints;

namespace OrderFlow.Api.Tests;

[Collection(ApiCollection.Name)]
public class SecurityTests(ApiFixture api)
{
    // Redirects would hide a 302 to a login page behind another status code.
    private readonly HttpClient _anonymous =
        api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    [Theory]
    [InlineData("GET", "/api/admin/orders?status=Received")]
    [InlineData("GET", "/api/admin/orders?status=Ready")]
    [InlineData("POST", "/api/admin/orders/1001/ready")]
    [InlineData("GET", "/api/auth/me")]
    [InlineData("POST", "/api/auth/logout")]
    public async Task Staff_endpoints_reject_anonymous_requests(string method, string url)
    {
        var response = await _anonymous.SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(ApiFixture.StaffUsername, "wrong-password")]
    [InlineData("unknown-user", "wrong-password")]
    [InlineData(null, null)]
    public async Task Login_with_wrong_credentials_is_rejected(string? username, string? password)
    {
        var response = await ApiFixture.PostWithCsrfAsync(
            _anonymous, "/api/auth/login", new LoginRequest(username, password));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _anonymous.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Login_without_csrf_token_is_rejected()
    {
        var response = await _anonymous.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(ApiFixture.StaffUsername, ApiFixture.StaffPassword));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Changing_status_without_csrf_token_is_rejected()
    {
        var staff = await api.CreateStaffClientAsync();

        var response = await staff.PostAsync("/api/admin/orders/1001/ready", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Staff_cookie_has_secure_attributes()
    {
        var response = await ApiFixture.PostWithCsrfAsync(
            _anonymous, "/api/auth/login", new LoginRequest(ApiFixture.StaffUsername, ApiFixture.StaffPassword));

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("orderflow.staff="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        var staff = await api.CreateStaffClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/api/auth/me")).StatusCode);

        var response = await ApiFixture.PostWithCsrfAsync(staff, "/api/auth/logout");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await staff.GetAsync("/api/admin/orders?status=Received")).StatusCode);
    }
}
