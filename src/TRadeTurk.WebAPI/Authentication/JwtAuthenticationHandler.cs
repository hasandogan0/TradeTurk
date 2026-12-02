using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using TRadeTurk.Infrastructure.Services;

namespace TRadeTurk.WebAPI.Authentication;

public class JwtAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string HubPath = "/priceHub";
    private static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);

    private readonly IConfiguration _configuration;

    public JwtAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IConfiguration configuration)
        : base(options, logger, encoder)
    {
        _configuration = configuration;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var token = ReadToken();
        if (token == null)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var principal = ValidateToken(token);
        return Task.FromResult(principal == null
            ? AuthenticateResult.Fail("Invalid token.")
            : AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
    }

    private string? ReadToken()
    {
        var authorization = Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(authorization) && authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var headerToken = authorization["Bearer ".Length..].Trim();
            return headerToken.Length == 0 ? null : headerToken;
        }

        // Browsers cannot send headers on WebSocket/SSE connections, so SignalR passes the
        // token in the query string. Accept it only for the hub endpoint.
        if (Request.Path.StartsWithSegments(HubPath))
        {
            var queryToken = Request.Query["access_token"].ToString();
            return string.IsNullOrWhiteSpace(queryToken) ? null : queryToken;
        }

        return null;
    }

    private ClaimsPrincipal? ValidateToken(string token)
    {
        try
        {
            var parts = token.Split('.');
            if (parts.Length != 3) return null;

            var settings = JwtSettings.FromConfiguration(_configuration);

            using (var header = JsonDocument.Parse(Base64UrlDecode(parts[0])))
            {
                if (!HasString(header.RootElement, "alg", "HS256")) return null;
            }

            var expectedSignature = Sign($"{parts[0]}.{parts[1]}", settings.Secret);
            if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expectedSignature), Encoding.ASCII.GetBytes(parts[2])))
            {
                return null;
            }

            using var payload = JsonDocument.Parse(Base64UrlDecode(parts[1]));
            var root = payload.RootElement;
            var now = DateTimeOffset.UtcNow;

            if (!HasString(root, "iss", settings.Issuer) || !HasString(root, "aud", settings.Audience)) return null;
            if (!TryGetUnixTime(root, "exp", out var exp) || exp + ClockSkew < now) return null;
            if (TryGetUnixTime(root, "nbf", out var nbf) && nbf - ClockSkew > now) return null;
            if (!root.TryGetProperty("sub", out var sub) || sub.ValueKind != JsonValueKind.String || !Guid.TryParse(sub.GetString(), out var userId)) return null;

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userId.ToString()),
                new("sub", userId.ToString())
            };

            AddClaim(root, ClaimTypes.Name, claims);
            AddClaim(root, ClaimTypes.Email, claims);

            return new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        }
        catch (Exception ex) when (ex is FormatException or JsonException or InvalidOperationException or ArgumentException)
        {
            Logger.LogDebug(ex, "Malformed bearer token rejected.");
            return null;
        }
    }

    private static bool TryGetUnixTime(JsonElement root, string property, out DateTimeOffset value)
    {
        value = default;
        if (!root.TryGetProperty(property, out var element) || element.ValueKind != JsonValueKind.Number || !element.TryGetInt64(out var seconds))
        {
            return false;
        }

        value = DateTimeOffset.FromUnixTimeSeconds(seconds);
        return true;
    }

    private static bool HasString(JsonElement root, string property, string expected)
    {
        return root.TryGetProperty(property, out var value)
            && value.ValueKind == JsonValueKind.String
            && value.GetString() == expected;
    }

    private static void AddClaim(JsonElement root, string claimType, ICollection<Claim> claims)
    {
        if (root.TryGetProperty(claimType, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()))
        {
            claims.Add(new Claim(claimType, value.GetString()!));
        }
    }

    private static string Sign(string value, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Base64UrlEncode(hmac.ComputeHash(Encoding.UTF8.GetBytes(value)));
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static byte[] Base64UrlDecode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
        return Convert.FromBase64String(padded);
    }
}
