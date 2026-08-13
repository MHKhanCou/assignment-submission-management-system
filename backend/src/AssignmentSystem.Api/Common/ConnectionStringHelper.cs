namespace AssignmentSystem.Api.Common;

public static class ConnectionStringHelper
{
    /// <summary>
    /// Accepts either a normal Npgsql keyword connection string or a postgres:// URL
    /// (the format Neon, Supabase, Render and Heroku hand out) and returns Npgsql keyword form.
    /// </summary>
    public static string Normalize(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return connectionString;

        var trimmed = connectionString.Trim();

        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var uri = new Uri(trimmed);
        var userInfo = uri.UserInfo.Split(':', 2);
        var username = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var database = uri.AbsolutePath.TrimStart('/');
        var port = uri.Port > 0 ? uri.Port : 5432;

        // Hosted Postgres providers require TLS; default to it unless the URL says otherwise.
        var sslMode = uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .Where(parts => parts.Length == 2 && parts[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase))
            .Select(parts => Uri.UnescapeDataString(parts[1]))
            .FirstOrDefault() ?? "Require";

        var builder = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = port,
            Username = username,
            Password = password,
            Database = database,
            SslMode = Enum.TryParse<Npgsql.SslMode>(sslMode, ignoreCase: true, out var parsed)
                ? parsed
                : Npgsql.SslMode.Require
        };

        return builder.ConnectionString;
    }
}
