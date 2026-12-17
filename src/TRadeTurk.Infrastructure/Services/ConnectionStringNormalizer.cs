namespace TRadeTurk.Infrastructure.Services;

/// <summary>
/// Hosting providers such as Render hand out URI style addresses (postgresql://..., redis://...),
/// which Npgsql and StackExchange.Redis do not parse. Converts them to the key/value formats;
/// anything that is not such a URI is returned unchanged.
/// </summary>
public static class ConnectionStringNormalizer
{
    public static string? Postgres(string? value)
    {
        if (!TryParse(value, out var uri, "postgres", "postgresql")) return value;

        var (user, password) = Credentials(uri);
        var builder = new System.Data.Common.DbConnectionStringBuilder
        {
            ["Host"] = uri.Host,
            ["Port"] = uri.Port > 0 ? uri.Port : 5432,
            ["Database"] = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'))
        };
        if (user.Length > 0) builder["Username"] = user;
        if (password.Length > 0) builder["Password"] = password;
        return builder.ConnectionString;
    }

    public static string Redis(string value)
    {
        if (!TryParse(value, out var uri, "redis", "rediss")) return value;

        var (user, password) = Credentials(uri);
        var result = $"{uri.Host}:{(uri.Port > 0 ? uri.Port : 6379)}";
        if (user.Length > 0) result += $",user={user}";
        if (password.Length > 0) result += $",password={password}";
        if (uri.Scheme == "rediss") result += ",ssl=true";
        return result;
    }

    private static bool TryParse(string? value, out Uri uri, params string[] schemes) =>
        // Require "://": "redis:6379" (host:port) would otherwise parse as a URI with scheme "redis".
        Uri.TryCreate(value, UriKind.Absolute, out uri!)
        && schemes.Contains(uri.Scheme)
        && value!.Contains("://", StringComparison.Ordinal);

    private static (string User, string Password) Credentials(Uri uri)
    {
        var parts = uri.UserInfo.Split(':', 2);
        return (Uri.UnescapeDataString(parts[0]), parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty);
    }
}
