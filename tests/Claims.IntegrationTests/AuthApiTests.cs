using System.Net;
using System.Net.Http.Json;
using Claims.Application.Claims.Dtos;
using Claims.Infrastructure.Seed;
using Xunit;

namespace Claims.IntegrationTests;

public sealed class AuthApiTests : ApiTestBase
{
    public AuthApiTests(ClaimsApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Login_with_demo_credentials_returns_token_and_profile()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "manager.apac@chubb-demo.com", password = DatabaseSeeder.DemoPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth!.Token));
        Assert.True(auth.ExpiresAtUtc > DateTime.UtcNow);
        Assert.Equal("manager.apac@chubb-demo.com", auth.User.Email);
        Assert.Equal("Manager", auth.User.Role.ToString());
        Assert.Null(auth.User.Market);
    }

    [Fact]
    public async Task Token_from_login_is_accepted_by_the_me_endpoint()
    {
        var token = await LoginAsync("claimant.au@chubb-demo.com");
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);

        var me = await ReadAsync<UserDto>(await client.GetAsync("/api/auth/me"));

        Assert.Equal("claimant.au@chubb-demo.com", me.Email);
        Assert.Equal("Claimant", me.Role.ToString());
        Assert.Equal("AU", me.Market.ToString());
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401_problem_details()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "manager.apac@chubb-demo.com", password = "not-the-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Login_with_unknown_email_returns_the_same_401()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "nobody@chubb-demo.com", password = DatabaseSeeder.DemoPassword });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_with_invalid_email_format_returns_400()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "not-an-email", password = DatabaseSeeder.DemoPassword });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Me_without_a_token_returns_401()
    {
        var response = await Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Claims_without_a_token_returns_401()
    {
        var response = await Client.GetAsync("/api/claims");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Health_endpoint_is_anonymous()
    {
        var response = await Client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
