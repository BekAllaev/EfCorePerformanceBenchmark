using BenchmarkDotNet.Running;
using EfCorePerformanceBenchmark.Context;
using EfCorePerformanceBenchmark.Seeding;
using Microsoft.EntityFrameworkCore;

// Usage (always in Release, BenchmarkDotNet refuses to measure Debug builds):
//   dotnet run -c Release -- migrate              apply EF Core migrations
//   dotnet run -c Release -- seed [--force]       fill the database with fake data
//   dotnet run -c Release -- setup                migrate + seed
//   dotnet run -c Release -- bench [BDN args]     run benchmarks, e.g. --filter *Tracking*

var command = args.FirstOrDefault()?.ToLowerInvariant();
var rest = args.Skip(1).ToArray();

switch (command)
{
    case "migrate":
        await MigrateAsync();
        return 0;

    case "seed":
        await new DataSeeder(DatabaseSettings.ConnectionString).SeedAsync(force: rest.Contains("--force"));
        return 0;

    case "setup":
        await MigrateAsync();
        await new DataSeeder(DatabaseSettings.ConnectionString).SeedAsync(force: rest.Contains("--force"));
        return 0;

    case "bench":
        // Without --filter BenchmarkDotNet shows an interactive menu of all [Benchmark] classes.
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(rest);
        return 0;

    default:
        Console.WriteLine("""
            Commands:
              migrate              Apply EF Core migrations to the database
              seed [--force]       Generate fake data (--force deletes existing data first)
              setup [--force]      migrate + seed
              bench [args]         Run benchmarks; args go to BenchmarkDotNet, e.g.
                                   bench --filter *Tracking*
                                   bench --list flat

            Example: dotnet run -c Release -- setup
            """);
        return command is null ? 0 : 1;
}

static async Task MigrateAsync()
{
    await using var db = new BenchmarkDbContext(BenchmarkDbContext.CreateOptions());
    Console.WriteLine("Applying migrations...");
    await db.Database.MigrateAsync();
    Console.WriteLine("Database is up to date.");
}
