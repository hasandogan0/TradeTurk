using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TRadeTurk.IntegrationTests;

internal static class AuthTestExtensions
{
    public const string RefreshCookieName = "tradeturk_refresh";
    public const string CsrfHeaderName = "X-TradeTurk-Csrf";

    public static async Task AuthenticateAsSeededUserAsync(this HttpClient client)
    {
        var session = await client.LoginAsync("test@example.com", "Test12345!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
    }

    /// <summary>Client that does not store cookies, so tests control exactly which refresh cookie is sent.</summary>
    public static HttpClient CreateCookielessClient(this TestWebApplicationFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    public static async Task<TestSession> LoginAsync(this HttpClient client, string emailOrUserName, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { emailOrUserName, password });
        response.EnsureSuccessStatusCode();
        return await TestSession.FromResponseAsync(response);
    }

    public static Task<HttpResponseMessage> RefreshAsync(this HttpClient client, string? refreshCookie, bool includeCsrfHeader = true)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        if (includeCsrfHeader) request.Headers.Add(CsrfHeaderName, "1");
        if (refreshCookie != null) request.Headers.Add("Cookie", $"{RefreshCookieName}={refreshCookie}");
        return client.SendAsync(request);
    }

    public static Task<HttpResponseMessage> LogoutAsync(this HttpClient client, string accessToken, string? refreshCookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        request.Headers.Add(CsrfHeaderName, "1");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (refreshCookie != null) request.Headers.Add("Cookie", $"{RefreshCookieName}={refreshCookie}");
        return client.SendAsync(request);
    }

    public static string? ReadRefreshCookie(this HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values
                .Where(v => v.StartsWith($"{RefreshCookieName}=", StringComparison.Ordinal))
                .Select(v => v[(RefreshCookieName.Length + 1)..].Split(';')[0])
                .FirstOrDefault(v => v.Length > 0)
            : null;

    public static string RefreshSetCookieHeader(this HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").First(v => v.StartsWith($"{RefreshCookieName}=", StringComparison.Ordinal));

    public sealed record TestSession(string Token, string RefreshCookie, string Body)
    {
        public static async Task<TestSession> FromResponseAsync(HttpResponseMessage response)
        {
            var body = await response.Content.ReadAsStringAsync();
            var parsed = System.Text.Json.JsonSerializer.Deserialize<AuthResponse>(body, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
            return new TestSession(parsed.Token, response.ReadRefreshCookie() ?? string.Empty, body);
        }
    }

    public sealed class AuthResponse
    {
        public string Token { get; set; } = string.Empty;
    }
}
