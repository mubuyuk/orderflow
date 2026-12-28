using System.Net;

namespace OrderFlow.Api.Tests;

[Collection(ApiCollection.Name)]
public class FrontendHostingTests(ApiFixture api)
{
    private readonly HttpClient _client = api.CreateClient();

    [Theory]
    [InlineData("/")]
    [InlineData("/admin")]
    [InlineData("/admin/")]
    public async Task Pages_return_the_frontend(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoCache);
        Assert.Equal(ApiFixture.FrontendHtml, await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("GET", "/api", HttpStatusCode.NotFound)]
    [InlineData("GET", "/api/unknown", HttpStatusCode.NotFound)]
    [InlineData("POST", "/api/unknown", HttpStatusCode.NotFound)]
    [InlineData("GET", "/api/admin/unknown", HttpStatusCode.NotFound)]
    [InlineData("GET", "/api/orders", HttpStatusCode.MethodNotAllowed)]
    [InlineData("GET", "/unknown", HttpStatusCode.NotFound)]
    [InlineData("GET", "/admin/unknown", HttpStatusCode.NotFound)]
    [InlineData("GET", "/assets/missing.js", HttpStatusCode.NotFound)]
    public async Task Other_routes_never_return_the_frontend(string method, string url, HttpStatusCode expected)
    {
        var response = await _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
