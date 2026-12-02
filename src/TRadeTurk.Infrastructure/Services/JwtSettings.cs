using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace TRadeTurk.Infrastructure.Services;

/// <summary>
/// Strongly validated JWT configuration. There is intentionally no hard-coded fallback
/// secret: the application refuses to start (or to issue/validate tokens) without one.
/// </summary>
public sealed record JwtSettings(string Issuer, string Audience, string Secret, TimeSpan AccessTokenLifetime)
{
    public const int MinimumSecretBytes = 32;
    public static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);

    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Secret));

    public static JwtSettings FromConfiguration(IConfiguration configuration)
    {
        var secret = configuration["Jwt:Secret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException("Jwt:Secret yapilandirilmamis. Ortam degiskeni (Jwt__Secret) veya secret store ile tanimlayin.");
        }

        if (Encoding.UTF8.GetByteCount(secret) < MinimumSecretBytes)
        {
            throw new InvalidOperationException($"Jwt:Secret en az {MinimumSecretBytes} bayt olmalidir.");
        }

        var minutes = int.TryParse(configuration["Jwt:AccessTokenMinutes"], out var parsed) && parsed > 0 ? parsed : 15;

        return new JwtSettings(
            configuration["Jwt:Issuer"] ?? "TRadeTurk",
            configuration["Jwt:Audience"] ?? "TRadeTurkFrontend",
            secret,
            TimeSpan.FromMinutes(minutes));
    }

    public TokenValidationParameters CreateValidationParameters() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Audience,
        ValidateLifetime = true,
        RequireExpirationTime = true,
        RequireSignedTokens = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = SigningKey,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = ClockSkew,
        NameClaimType = System.Security.Claims.ClaimTypes.Name
    };
}
