using System.Net;
using FluentAssertions;

namespace TRadeTurk.IntegrationTests;

public class SecurityEndpointsTests
{
    [Fact]
    public async Task Login_ShouldSetHttpOnlyRefreshCookieAndNotReturnItInBody()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateCookielessClient();

        var response = await client.PostAsync("/api/auth/login", System.Net.Http.Json.JsonContent.Create(new { emailOrUserName = "test@example.com", password = "Test12345!" }));
        var session = await AuthTestExtensions.TestSession.FromResponseAsync(response);

        session.RefreshCookie.Should().NotBeNullOrWhiteSpace();
        session.Body.Should().NotContainEquivalentOf("refreshToken");
        var setCookie = response.RefreshSetCookieHeader().ToLowerInvariant();
        setCookie.Should().Contain("httponly").And.Contain("samesite=strict").And.Contain("path=/api/auth");
    }

    [Fact]
    public async Task RefreshToken_ShouldReturnNewAccessTokenAndRotateCookie()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateCookielessClient();
        var session = await client.LoginAsync("test@example.com", "Test12345!");

        var refresh = await client.RefreshAsync(session.RefreshCookie);

        refresh.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshed = await AuthTestExtensions.TestSession.FromResponseAsync(refresh);
        refreshed.Token.Should().NotBeNullOrWhiteSpace();
        refreshed.RefreshCookie.Should().NotBe(session.RefreshCookie);
    }

    [Fact]
    public async Task Refresh_WithoutCsrfHeader_ShouldBeRejected()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateCookielessClient();
        var session = await client.LoginAsync("test@example.com", "Test12345!");

        var refresh = await client.RefreshAsync(session.RefreshCookie, includeCsrfHeader: false);

        refresh.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_WithCookieHandlingClient_ShouldWorkWithoutManualCookie()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClient();
        await client.LoginAsync("test@example.com", "Test12345!");

        var refresh = await client.RefreshAsync(refreshCookie: null);

        refresh.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Logout_ShouldRevokeRefreshToken()
    {
        await using var factory = new TestWebApplicationFactory();
        var client = factory.CreateCookielessClient();
        var session = await client.LoginAsync("test@example.com", "Test12345!");

        var logout = await client.LogoutAsync(session.Token, session.RefreshCookie);
        logout.StatusCode.Should().Be(HttpStatusCode.OK);

        var refresh = await client.RefreshAsync(session.RefreshCookie);
        refresh.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
