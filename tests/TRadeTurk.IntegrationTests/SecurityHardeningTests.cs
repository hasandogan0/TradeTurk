using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using FluentAssertions;

namespace TRadeTurk.IntegrationTests;

public class SecurityHardeningTests
{
    private const string Email = "test@example.com";
    private const string Password = "Test12345!";

    [Theory]
    [InlineData("/api/wallet/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")]
    [InlineData("/api/assets/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")]
    public async Task UserIdRoutes_ShouldNotExposeOtherUsersData(string url)
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await RegisterAsync(client, "intruder@example.com", "intruder");

        var response = await client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UnsignedToken_ShouldBeRejected()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        var header = Base64Url("{\"alg\":\"none\",\"typ\":\"JWT\"}");
        var payload = Base64Url($"{{\"iss\":\"TRadeTurk\",\"aud\":\"TRadeTurkFrontend\",\"sub\":\"{TestWebApplicationFactory.TestUserId}\",\"exp\":{DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds()}}}");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", $"{header}.{payload}.");

        var response = await client.GetAsync("/api/wallet/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task MalformedToken_ShouldReturnUnauthorizedInsteadOfServerError()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "abc.%%%.def");

        var response = await client.GetAsync("/api/wallet/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RepeatedFailedLogins_ShouldLockTheAccount()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            var failed = await client.PostAsJsonAsync("/api/auth/login", new { emailOrUserName = Email, password = "Wrong-Password1" });
            failed.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        var locked = await client.PostAsJsonAsync("/api/auth/login", new { emailOrUserName = Email, password = Password });

        locked.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await locked.Content.ReadAsStringAsync()).Should().Contain("Cok fazla basarisiz giris");
    }

    [Fact]
    public async Task ReusedRefreshToken_ShouldRevokeTheWholeSession()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        var auth = await LoginAsync(client);

        var first = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = auth.RefreshToken });
        first.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotated = await first.Content.ReadFromJsonAsync<AuthResponse>();

        var reuse = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = auth.RefreshToken });
        reuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var afterReuse = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = rotated!.RefreshToken });
        afterReuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ChangePassword_WithWeakPassword_ShouldBeRejected()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.AuthenticateAsSeededUserAsync();

        var response = await client.PutAsJsonAsync("/api/users/me/password", new { currentPassword = Password, newPassword = "1" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ChangePassword_ShouldRevokeExistingRefreshTokens()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        var auth = await LoginAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        var change = await client.PutAsJsonAsync("/api/users/me/password", new { currentPassword = Password, newPassword = "NewSecret123" });
        change.StatusCode.Should().Be(HttpStatusCode.OK);

        var refresh = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = auth.RefreshToken });
        refresh.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_WithAnotherUsersRefreshToken_ShouldNotRevokeIt()
    {
        await using var factory = new TestWebApplicationFactory();
        var victimClient = factory.CreateClient();
        var victim = await LoginAsync(victimClient);

        var attacker = factory.CreateClient();
        var attackerAuth = await RegisterAsync(attacker, "attacker@example.com", "attacker");
        attacker.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", attackerAuth.Token);
        await attacker.PostAsJsonAsync("/api/auth/logout", new { refreshToken = victim.RefreshToken });

        var refresh = await victimClient.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = victim.RefreshToken });
        refresh.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("/api/prices/FAKECOIN")]
    [InlineData("/api/prices/BTCUSDT&limit=5")]
    public async Task UnsupportedPriceSymbol_ShouldReturnBadRequest(string url)
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task InstantTrade_WithUnsupportedSymbol_ShouldBeRejected()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.AuthenticateAsSeededUserAsync();

        var response = await client.PostAsJsonAsync("/api/trade/buy", new { symbol = "PEPEUSDT", amount = 1m, requestedPrice = 1m });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PendingOrders_ShouldReserveBalance()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.AuthenticateAsSeededUserAsync();

        // Seeded wallet: 100,000 USDT. A pending limit buy of 1.5 BTC @ 40,000 reserves ~60,060 USDT.
        var first = await client.PostAsJsonAsync("/api/orders", new { symbol = "BTCUSDT", side = "BUY", type = "LIMIT", quantity = 1.5m, price = 40000m });
        first.StatusCode.Should().Be(HttpStatusCode.OK);

        var second = await client.PostAsJsonAsync("/api/orders", new { symbol = "BTCUSDT", side = "BUY", type = "LIMIT", quantity = 1.5m, price = 40000m });
        second.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var instant = await client.PostAsJsonAsync("/api/trade/buy", new { symbol = "BTCUSDT", amount = 1m, requestedPrice = 50000m });
        instant.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PendingSellOrders_ShouldReserveAssets()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.AuthenticateAsSeededUserAsync();

        // Seeded asset: 2 BTC. Reserve 1.5 BTC with a take-profit sell above the market.
        var order = await client.PostAsJsonAsync("/api/orders", new { symbol = "BTCUSDT", side = "SELL", type = "TAKE_PROFIT", quantity = 1.5m, triggerPrice = 60000m });
        order.StatusCode.Should().Be(HttpStatusCode.OK);

        var sell = await client.PostAsJsonAsync("/api/trade/sell", new { symbol = "BTCUSDT", amount = 1m, requestedPrice = 50000m });
        sell.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task InstantTrade_ShouldHonourMaxSlippage()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.AuthenticateAsSeededUserAsync();

        var response = await client.PostAsJsonAsync("/api/trade/buy", new { symbol = "BTCUSDT", amount = 0.01m, requestedPrice = 40000m, maxSlippagePercent = 1m });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("kayma");
    }

    [Fact]
    public async Task Responses_ShouldIncludeSecurityHeaders()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.GetValues("X-Content-Type-Options").Should().Contain("nosniff");
        response.Headers.GetValues("X-Frame-Options").Should().Contain("DENY");
    }

    private static async Task<AuthResponse> LoginAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { emailOrUserName = Email, password = Password });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private static async Task<AuthResponse> RegisterAsync(HttpClient client, string email, string userName)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new { fullName = "Other User", email, userName, password = "Other12345!" });
        response.EnsureSuccessStatusCode();
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return auth;
    }

    private static string Base64Url(string json) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private sealed class AuthResponse
    {
        public string Token { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
    }
}
