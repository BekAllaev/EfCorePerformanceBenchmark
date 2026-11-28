namespace EfCorePerformanceBenchmark.Context.Configurations;

/// <summary>Column lengths shared by the int-key and Guid-key models so both have the same row size.</summary>
public static class ColumnLengths
{
    public const int Name = 200;
    public const int Description = 1000;
}
