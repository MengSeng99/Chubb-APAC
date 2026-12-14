using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Claims.Application.Claims.Dtos;
using Claims.Infrastructure.Seed;
using Xunit;

namespace Claims.IntegrationTests;

/// <summary>Shared helpers: sign in a demo user and read typed JSON payloads.</summary>
public abstract class ApiTestBase : IClassFixture<ClaimsApiFactory>, IDisposable
{
    protected ApiTestBase(ClaimsApiFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected ClaimsApiFactory Factory { get; }

    protected HttpClient Client { get; }

    protected async Task<string> LoginAsync(string email, string password = DatabaseSeeder.DemoPassword)
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth!.Token));
        return auth.Token;
    }

    protected async Task<HttpClient> AsUserAsync(string email)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await LoginAsync(email));
        return client;
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var payload = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Expected success but got {(int)response.StatusCode}: {payload}");

        var value = JsonSerializer.Deserialize<T>(payload, JsonOptions);
        Assert.NotNull(value);
        return value!;
    }

    protected async Task<ClaimSummaryDto> FindClaimAsync(HttpClient client, string claimNumber)
    {
        var page = await ReadAsync<PagedClaims>(
            await client.GetAsync($"/api/claims?search={Uri.EscapeDataString(claimNumber)}&pageSize=50"));

        return Assert.Single(page.Items, c => c.ClaimNumber == claimNumber);
    }

    public void Dispose()
    {
        Client.Dispose();
        GC.SuppressFinalize(this);
    }

    private sealed record PagedClaims(
        IReadOnlyList<ClaimSummaryDto> Items,
        int Page,
        int PageSize,
        int TotalCount);
}
