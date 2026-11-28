using Microsoft.Extensions.Configuration;

namespace EfCorePerformanceBenchmark.Context;

/// <summary>
/// Reads the connection string. Sources, from lowest to highest priority:
/// <list type="number">
///   <item><c>appsettings.json</c>: the committed default (local SQL Server, Windows auth).</item>
///   <item><c>appsettings.Local.json</c>: your own override, git-ignored.</item>
///   <item>Environment variable <c>ConnectionStrings__Default</c>.</item>
/// </list>
/// Files are resolved from <see cref="AppContext.BaseDirectory"/> so that the
/// BenchmarkDotNet child processes find them too.
/// </summary>
public static class DatabaseSettings
{
    private static readonly Lazy<string> _connectionString = new(Load);

    public static string ConnectionString => _connectionString.Value;

    private static string Load()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Local.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        return configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "Connection string 'Default' is not configured. " +
                "Set it in appsettings.json, appsettings.Local.json or the ConnectionStrings__Default environment variable.");
    }
}
