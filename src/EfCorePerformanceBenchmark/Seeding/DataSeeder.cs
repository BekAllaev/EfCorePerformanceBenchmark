using System.Data;
using System.Diagnostics;
using EfCorePerformanceBenchmark.Context;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EfCorePerformanceBenchmark.Seeding;

/// <summary>
/// Fills the database with fake data: <see cref="SeedSettings.CategoryCount"/> categories with
/// <see cref="SeedSettings.ProductsPerCategory"/> products each, for both the int-key and the Guid-key model.
/// <para>
/// Seeding is deliberately not part of a migration: migrations describe the schema, and a million
/// rows in <c>HasData</c> would turn the migration and the model snapshot into huge C# files.
/// Rows are inserted with <see cref="SqlBulkCopy"/>, which takes seconds instead of the minutes
/// <c>SaveChanges</c> would need; insert speed through EF is measured in the benchmarks instead.
/// </para>
/// </summary>
public sealed class DataSeeder(string connectionString)
{
    private const int BulkCopyTimeoutSeconds = 600;

    public async Task SeedAsync(bool force, CancellationToken cancellationToken = default)
    {
        await using (var db = new BenchmarkDbContext(BenchmarkDbContext.CreateOptions(connectionString)))
        {
            var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
            if (pending.Count > 0)
            {
                throw new InvalidOperationException(
                    $"The database has {pending.Count} pending migration(s). Run the 'migrate' command first.");
            }
        }

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var existing = await CountAsync(connection, "Categories", cancellationToken)
                       + await CountAsync(connection, "GuidCategories", cancellationToken);
        if (existing > 0)
        {
            if (!force)
            {
                Console.WriteLine("The database already contains data, skipping. Use 'seed --force' to recreate it.");
                return;
            }

            Console.WriteLine("Deleting existing data...");
            await ClearAsync(connection, cancellationToken);
        }

        var stopwatch = Stopwatch.StartNew();
        var generator = new FakeDataGenerator();

        var categories = generator.GenerateCategories(SeedSettings.CategoryCount);
        var guidCategoryIds = categories.Select(_ => GuidGenerators.SqlServerSequential()).ToArray();

        await BulkCopyAsync(connection, "Categories", BuildIntCategoryTable(categories), keepIdentity: true, cancellationToken);
        await BulkCopyAsync(connection, "GuidCategories", BuildGuidCategoryTable(categories, guidCategoryIds), keepIdentity: false, cancellationToken);

        var nextProductId = 1;
        for (var i = 0; i < categories.Count; i++)
        {
            var products = generator.GenerateProducts(SeedSettings.ProductsPerCategory);

            await BulkCopyAsync(connection, "Products", BuildIntProductTable(products, categoryId: i + 1, firstId: nextProductId), keepIdentity: true, cancellationToken);
            await BulkCopyAsync(connection, "GuidProducts", BuildGuidProductTable(products, guidCategoryIds[i]), keepIdentity: false, cancellationToken);

            nextProductId += products.Count;
            Console.Write($"\rSeeded {i + 1}/{categories.Count} categories ({nextProductId - 1:N0} products per model)");
        }

        Console.WriteLine();

        // Ids were inserted explicitly (KeepIdentity), so let the identity continue after the max Id.
        await ExecuteAsync(connection, "DBCC CHECKIDENT ('Categories', RESEED); DBCC CHECKIDENT ('Products', RESEED);", cancellationToken);
        await ExecuteAsync(connection, "UPDATE STATISTICS Categories; UPDATE STATISTICS Products; UPDATE STATISTICS GuidCategories; UPDATE STATISTICS GuidProducts;", cancellationToken);

        Console.WriteLine($"Done in {stopwatch.Elapsed:mm\\:ss}.");
    }

    private static async Task ClearAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        // Product tables are not referenced by FKs, so they can be truncated; category tables are, so DELETE them.
        await ExecuteAsync(connection, """
            TRUNCATE TABLE Products;
            TRUNCATE TABLE GuidProducts;
            DELETE FROM Categories;
            DELETE FROM GuidCategories;
            DBCC CHECKIDENT ('Categories', RESEED, 0);
            """, cancellationToken);
    }

    private static DataTable BuildIntCategoryTable(List<CategoryData> categories)
    {
        var table = CreateCategoryTable(typeof(int));
        for (var i = 0; i < categories.Count; i++)
        {
            table.Rows.Add(i + 1, categories[i].Name, categories[i].Description);
        }

        return table;
    }

    private static DataTable BuildGuidCategoryTable(List<CategoryData> categories, Guid[] ids)
    {
        var table = CreateCategoryTable(typeof(Guid));
        for (var i = 0; i < categories.Count; i++)
        {
            table.Rows.Add(ids[i], categories[i].Name, categories[i].Description);
        }

        return table;
    }

    private static DataTable BuildIntProductTable(List<ProductData> products, int categoryId, int firstId)
    {
        var table = CreateProductTable(typeof(int));
        for (var i = 0; i < products.Count; i++)
        {
            var p = products[i];
            table.Rows.Add(firstId + i, categoryId, p.Name, p.Description, p.StockQuantity, p.DeliveredAt, p.IsOnSale);
        }

        return table;
    }

    private static DataTable BuildGuidProductTable(List<ProductData> products, Guid categoryId)
    {
        var table = CreateProductTable(typeof(Guid));
        foreach (var p in products)
        {
            table.Rows.Add(GuidGenerators.SqlServerSequential(), categoryId, p.Name, p.Description, p.StockQuantity, p.DeliveredAt, p.IsOnSale);
        }

        return table;
    }

    private static DataTable CreateCategoryTable(Type keyType)
    {
        var table = new DataTable();
        table.Columns.Add("Id", keyType);
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Description", typeof(string));
        return table;
    }

    private static DataTable CreateProductTable(Type keyType)
    {
        var table = new DataTable();
        table.Columns.Add("Id", keyType);
        table.Columns.Add("CategoryId", keyType);
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Description", typeof(string));
        table.Columns.Add("StockQuantity", typeof(int));
        table.Columns.Add("DeliveredAt", typeof(DateTime));
        table.Columns.Add("IsOnSale", typeof(bool));
        return table;
    }

    private static async Task BulkCopyAsync(SqlConnection connection, string tableName, DataTable rows, bool keepIdentity, CancellationToken cancellationToken)
    {
        var options = SqlBulkCopyOptions.TableLock | SqlBulkCopyOptions.CheckConstraints;
        if (keepIdentity)
        {
            options |= SqlBulkCopyOptions.KeepIdentity;
        }

        using var bulkCopy = new SqlBulkCopy(connection, options, externalTransaction: null)
        {
            DestinationTableName = tableName,
            BatchSize = rows.Rows.Count,
            BulkCopyTimeout = BulkCopyTimeoutSeconds,
        };

        foreach (DataColumn column in rows.Columns)
        {
            bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
        }

        await bulkCopy.WriteToServerAsync(rows, cancellationToken);
    }

    private static async Task<int> CountAsync(SqlConnection connection, string tableName, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand($"SELECT COUNT(*) FROM [{tableName}]", connection);
        return (int)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    private static async Task ExecuteAsync(SqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
