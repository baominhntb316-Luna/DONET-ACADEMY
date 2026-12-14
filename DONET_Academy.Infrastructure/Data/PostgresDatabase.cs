using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DONET_Academy.Infrastructure.Data;

public static class PostgresDatabase
{
    public static void Configure(DbContextOptionsBuilder options, string? connection)
    {
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("Thiếu ConnectionStrings__DefaultConnection cho PostgreSQL.");

        if (connection.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            connection.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(connection);
            var credentials = uri.UserInfo.Split(':', 2);
            var cs = new NpgsqlConnectionStringBuilder
            {
                Host = uri.IdnHost,
                Port = uri.Port > 0 ? uri.Port : 5432,
                Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
                Username = Uri.UnescapeDataString(credentials[0]),
                Password = credentials.Length == 2 ? Uri.UnescapeDataString(credentials[1]) : "",
                // Render supplies a short DNS name on its private network.
                SslMode = uri.IdnHost.StartsWith("dpg-", StringComparison.OrdinalIgnoreCase) && !uri.IdnHost.Contains('.')
                    ? SslMode.Prefer : SslMode.Require
            };
            foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var setting = pair.Split('=', 2);
                if (setting.Length != 2 || !setting[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Dùng chuỗi kết nối Npgsql dạng Host=... để cấu hình thêm tùy chọn.");
                cs["SSL Mode"] = Uri.UnescapeDataString(setting[1]).Replace("-", "");
            }
            connection = cs.ConnectionString;
        }

        options.UseNpgsql(connection, pg => pg.MigrationsAssembly("DONET_Academy.Backend"));
    }
}
