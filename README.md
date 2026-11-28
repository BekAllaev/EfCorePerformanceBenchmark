# EfCorePerformanceBenchmark

Performance benchmarks of Entity Framework Core 11 against Microsoft SQL Server.
Stack: .NET 11, [BenchmarkDotNet](https://benchmarkdotnet.org/), and [Bogus](https://github.com/bchavez/Bogus) for fake data.

## Requirements

- .NET 11 SDK (the version is pinned in `global.json`).
- A local SQL Server (Developer / Express / LocalDB).

## Quick start

```bash
cd src/EfCorePerformanceBenchmark
dotnet run -c Release -- setup        # apply migrations + seed the database
dotnet run -c Release -- bench        # interactive benchmark menu
```

Always run in `Release`: BenchmarkDotNet refuses to measure Debug builds.

### Connection string

Default (`appsettings.json`):

```
Server=localhost;Database=EfCorePerformanceBenchmark;Trusted_Connection=True;TrustServerCertificate=True
```

You can override it in two ways, neither of which ends up in git:

- the file `src/EfCorePerformanceBenchmark/appsettings.Local.json` (listed in `.gitignore`):
  ```json
  { "ConnectionStrings": { "Default": "Server=.\\SQLEXPRESS;Database=EfCorePerformanceBenchmark;Trusted_Connection=True;TrustServerCertificate=True" } }
  ```
- the environment variable `ConnectionStrings__Default`.

## Commands

| Command | What it does |
|---|---|
| `migrate` | Applies EF Core migrations (`Database.MigrateAsync`) |
| `seed [--force]` | Generates the data. Skips if data already exists; `--force` deletes it and seeds again |
| `setup [--force]` | `migrate` + `seed` |
| `bench [args]` | Runs BenchmarkDotNet; all arguments are passed through to it |

`bench` examples:

```bash
dotnet run -c Release -- bench --filter *Tracking*          # one class
dotnet run -c Release -- bench --filter *KeyType* *KeyInsert*
dotnet run -c Release -- bench --filter *                   # everything
dotnet run -c Release -- bench --list tree                  # list benchmarks
dotnet run -c Release -- bench --filter *Paging* --job short   # faster, less precise
```

Reports (markdown, html, csv) are written to `BenchmarkDotNet.Artifacts/results/`.

## Data

Two identical models in separate tables; the only difference is the key type:

| Tables | Key | Rows |
|---|---|---|
| `Categories` / `Products` | `int IDENTITY` | 100 / 1,000,000 |
| `GuidCategories` / `GuidProducts` | `uniqueidentifier` (sequential) | 100 / 1,000,000 |

Product: `Id`, `CategoryId`, `Name`, `Description`, `StockQuantity`, `DeliveredAt`, `IsOnSale`.

**Why the data is not in a migration.** A migration describes only the schema. A million rows in `HasData`
would turn the migration and the `ModelSnapshot` into huge C# files. The seeder (`Seeding/DataSeeder.cs`)
generates the data with Bogus using a fixed seed (identical on every run) and writes it with `SqlBulkCopy`,
which takes seconds. Both models receive exactly the same rows.

## Benchmarks

| Class | What it compares |
|---|---|
| `TrackingBenchmarks` | Tracking vs `AsNoTracking` vs `AsNoTrackingWithIdentityResolution` (10,000 rows) |
| `LoadingBenchmarks` | `Include` vs `Include` + `AsSplitQuery` vs projection to a DTO (1 and 10 categories) |
| `CompiledQueryBenchmarks` | Plain LINQ vs `EF.CompileAsyncQuery` vs `FindAsync` (one row by PK) |
| `PagingBenchmarks` | `Skip/Take` (OFFSET) vs keyset (`WHERE Id > last`) on pages 1, 1,000 and 9,000 |
| `KeyTypeBenchmarks` | int vs Guid: lookup by PK, filter by FK, JOIN + GROUP BY over the whole table |
| `KeyInsertBenchmarks` | Inserting 100 / 1,000 rows: int IDENTITY vs Guid from EF / SQL Server sequential / random / v7 |

### About Guids

SQL Server sorts `uniqueidentifier` by its last 6 bytes first. As a result:

- `Guid.NewGuid()` (v4) is inserted at a random position in the clustered index, which causes page splits and fragmentation;
- `Guid.CreateVersion7()` is time-ordered for .NET but **not** for SQL Server, so it behaves almost like a random Guid;
- EF Core's sequential Guid (`SequentialGuidValueGenerator`) and `GuidGenerators.SqlServerSequential`
  increase in SQL Server's sort order.

`KeyInsertBenchmarks` deletes the inserted rows after every iteration, but the fragmentation caused by random/v7
Guids remains. Run `seed --force` before comparing runs again.

## Structure

```
src/EfCorePerformanceBenchmark/
├── Program.cs              entry point: migrate / seed / setup / bench
├── appsettings.json
├── Context/                DbContext, models, Fluent configurations, connection string
├── Migrations/             EF Core migrations
├── Seeding/                Bogus generator, SqlBulkCopy seeder, Guid generators
└── Benchmarks/             classes with [Benchmark] methods
```

## Migrations

`dotnet-ef` is set up as a local tool:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/EfCorePerformanceBenchmark
```

## Writing your own benchmark

```csharp
public class MyBenchmarks : DatabaseBenchmark      // database check + [MemoryDiagnoser]
{
    [Benchmark(Baseline = true)]
    public async Task<int> Variant1()
    {
        await using var db = CreateContext();       // a new context per invocation
        return await db.Products.CountAsync(p => p.IsOnSale);
    }

    [Benchmark]
    public async Task<int> Variant2() { /* ... */ }
}
```

One-time data preparation goes into `protected override void OnGlobalSetup()`.

## Notes

- BenchmarkDotNet `0.16.0-preview.2`: the stable 0.15.8 does not recognize the .NET 11 runtime and crashes.
  Upgrade once a stable 0.16 is released.
- The benchmarks measure the full round trip to SQL Server, so server load and its cache affect the results.
  For comparisons, run on the same machine without extra load.
