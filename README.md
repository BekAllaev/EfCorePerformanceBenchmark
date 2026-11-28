# EfCorePerformanceBenchmark

Бенчмарки производительности Entity Framework Core 11 на Microsoft SQL Server.
Стек: .NET 11, [BenchmarkDotNet](https://benchmarkdotnet.org/), [Bogus](https://github.com/bchavez/Bogus) для фейковых данных.

## Требования

- .NET 11 SDK (версия закреплена в `global.json`).
- Локальный SQL Server (Developer / Express / LocalDB).

## Быстрый старт

```bash
cd src/EfCorePerformanceBenchmark
dotnet run -c Release -- setup        # миграции + заполнение базы
dotnet run -c Release -- bench        # интерактивное меню бенчмарков
```

Запускать всегда в `Release`, Debug-сборки BenchmarkDotNet измерять отказывается.

### Строка подключения

По умолчанию (`appsettings.json`):

```
Server=localhost;Database=EfCorePerformanceBenchmark;Trusted_Connection=True;TrustServerCertificate=True
```

Переопределить можно двумя способами, оба не попадают в git:

- файл `src/EfCorePerformanceBenchmark/appsettings.Local.json` (в `.gitignore`):
  ```json
  { "ConnectionStrings": { "Default": "Server=.\\SQLEXPRESS;Database=EfCorePerformanceBenchmark;Trusted_Connection=True;TrustServerCertificate=True" } }
  ```
- переменная окружения `ConnectionStrings__Default`.

## Команды

| Команда | Что делает |
|---|---|
| `migrate` | Применяет миграции EF Core (`Database.MigrateAsync`) |
| `seed [--force]` | Генерирует данные. Если данные уже есть, пропускает. `--force` удаляет их и заливает заново |
| `setup [--force]` | `migrate` + `seed` |
| `bench [args]` | Запускает BenchmarkDotNet, все аргументы передаются ему |

Примеры для `bench`:

```bash
dotnet run -c Release -- bench --filter *Tracking*          # один класс
dotnet run -c Release -- bench --filter *KeyType* *KeyInsert*
dotnet run -c Release -- bench --filter *                   # всё подряд
dotnet run -c Release -- bench --list tree                  # список бенчмарков
dotnet run -c Release -- bench --filter *Paging* --job short   # быстрее, но менее точно
```

Отчёты (markdown, html, csv) сохраняются в `BenchmarkDotNet.Artifacts/results/`.

## Данные

Две одинаковые модели в разных таблицах, отличаются только типом ключа:

| Таблицы | Ключ | Строк |
|---|---|---|
| `Categories` / `Products` | `int IDENTITY` | 100 / 1 000 000 |
| `GuidCategories` / `GuidProducts` | `uniqueidentifier` (последовательный) | 100 / 1 000 000 |

Product: `Id`, `CategoryId`, `Name`, `Description`, `StockQuantity`, `DeliveredAt`, `IsOnSale`.

**Почему данные не в миграции.** Миграция описывает только схему. Миллион строк в `HasData` превратил бы
миграцию и `ModelSnapshot` в огромные C#-файлы. Сидер (`Seeding/DataSeeder.cs`) генерирует данные Bogus с
фиксированным seed (одинаковые при каждом запуске) и пишет их через `SqlBulkCopy`, это занимает секунды.
В обе модели записываются одни и те же строки.

## Бенчмарки

| Класс | Что сравнивает |
|---|---|
| `TrackingBenchmarks` | Tracking vs `AsNoTracking` vs `AsNoTrackingWithIdentityResolution` (10 000 строк) |
| `LoadingBenchmarks` | `Include` vs `Include` + `AsSplitQuery` vs проекция в DTO (1 и 10 категорий) |
| `CompiledQueryBenchmarks` | Обычный LINQ vs `EF.CompileAsyncQuery` vs `FindAsync` (одна строка по PK) |
| `PagingBenchmarks` | `Skip/Take` (OFFSET) vs keyset (`WHERE Id > last`) на страницах 1, 1 000, 9 000 |
| `KeyTypeBenchmarks` | int vs Guid: поиск по PK, фильтр по FK, JOIN + GROUP BY по всей таблице |
| `KeyInsertBenchmarks` | Вставка 100 / 1 000 строк: int IDENTITY vs Guid от EF / SQL Server sequential / random / v7 |

### Про Guid

SQL Server сортирует `uniqueidentifier` по последним 6 байтам в первую очередь. Поэтому:

- `Guid.NewGuid()` (v4) вставляется в случайное место кластерного индекса, отсюда page splits и фрагментация;
- `Guid.CreateVersion7()` упорядочен по времени для .NET, но **не** для SQL Server, и ведёт себя почти как случайный;
- последовательный Guid от EF Core (`SequentialGuidValueGenerator`) и `GuidGenerators.SqlServerSequential`
  растут в порядке SQL Server.

`KeyInsertBenchmarks` удаляет вставленные строки после каждой итерации, но фрагментация от random/v7
остаётся. Перед повторным сравнением выполни `seed --force`.

## Структура

```
src/EfCorePerformanceBenchmark/
├── Program.cs              точка входа: migrate / seed / setup / bench
├── appsettings.json
├── Context/                DbContext, модели, Fluent-конфигурации, строка подключения
├── Migrations/             миграции EF Core
├── Seeding/                Bogus-генератор, SqlBulkCopy-сидер, генераторы Guid
└── Benchmarks/             классы с [Benchmark]
```

## Миграции

`dotnet-ef` подключён как локальный инструмент:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/EfCorePerformanceBenchmark
```

## Как написать свой бенчмарк

```csharp
public class MyBenchmarks : DatabaseBenchmark      // проверка базы + [MemoryDiagnoser]
{
    [Benchmark(Baseline = true)]
    public async Task<int> Variant1()
    {
        await using var db = CreateContext();       // новый контекст на каждый вызов
        return await db.Products.CountAsync(p => p.IsOnSale);
    }

    [Benchmark]
    public async Task<int> Variant2() { /* ... */ }
}
```

Разовая подготовка данных пишется в `protected override void OnGlobalSetup()`.

## Заметки

- BenchmarkDotNet `0.16.0-preview.2`: стабильная 0.15.8 не распознаёт рантайм .NET 11 и падает.
  Когда выйдет стабильная 0.16, можно обновиться.
- Бенчмарки меряют путь через сеть до SQL Server, поэтому на результаты влияют нагрузка на сервер
  и его кэш. Для сравнения запускай на одной и той же машине, без лишней нагрузки.
