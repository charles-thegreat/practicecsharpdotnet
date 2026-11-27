using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Win32;

namespace PlantMaintenance.Api.Data;

public enum DatabaseProvider
{
    SqlServer,
    Sqlite,
}

public static class DatabaseSetup
{
    public const string DefaultSqlServerConnection =
        @"Server=(localdb)\MSSQLLocalDB;Database=PlantMaintenance;Trusted_Connection=True;TrustServerCertificate=True";

    public const string DefaultSqliteConnection = "Data Source=plant-maintenance.db";

    /// <summary>
    /// Registers AppDbContext for the configured provider. "Database:Provider" may be
    /// "SqlServer", "Sqlite", or "Auto" (LocalDB when it's installed, otherwise SQLite).
    /// </summary>
    public static DatabaseProvider AddAppDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var setting = configuration["Database:Provider"] ?? "Auto";
        var provider = setting.ToLowerInvariant() switch
        {
            "sqlserver" => DatabaseProvider.SqlServer,
            "sqlite" => DatabaseProvider.Sqlite,
            "auto" => IsLocalDbInstalled() ? DatabaseProvider.SqlServer : DatabaseProvider.Sqlite,
            _ => throw new InvalidOperationException(
                $"Unknown Database:Provider '{setting}'. Use SqlServer, Sqlite, or Auto."),
        };

        if (provider == DatabaseProvider.SqlServer)
        {
            var connection = configuration.GetConnectionString("SqlServer") ?? DefaultSqlServerConnection;
            services.AddDbContext<AppDbContext, SqlServerDbContext>(o => o.UseSqlServer(connection));
        }
        else
        {
            var connection = configuration.GetConnectionString("Sqlite") ?? DefaultSqliteConnection;
            services.AddDbContext<AppDbContext, SqliteDbContext>(o => o.UseSqlite(connection));
        }

        return provider;
    }

    private static bool IsLocalDbInstalled()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        using var key = Registry.LocalMachine.OpenSubKey(
            @"SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions");
        return key is not null && key.GetSubKeyNames().Length > 0;
    }
}

// Used by `dotnet ef` / Package Manager Console so migrations can be created for each
// provider without depending on which one the app picks at runtime.
public class SqlServerDbContextFactory : IDesignTimeDbContextFactory<SqlServerDbContext>
{
    public SqlServerDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SqlServerDbContext>()
            .UseSqlServer(DatabaseSetup.DefaultSqlServerConnection)
            .Options);
}

public class SqliteDbContextFactory : IDesignTimeDbContextFactory<SqliteDbContext>
{
    public SqliteDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SqliteDbContext>()
            .UseSqlite(DatabaseSetup.DefaultSqliteConnection)
            .Options);
}
