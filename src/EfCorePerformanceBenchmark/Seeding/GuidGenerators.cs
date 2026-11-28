namespace EfCorePerformanceBenchmark.Seeding;

/// <summary>
/// Ways to produce Guid keys. They behave very differently as a clustered index key in SQL Server:
/// <list type="bullet">
///   <item><see cref="Random"/>: <see cref="Guid.NewGuid"/> (v4). Every insert lands on a random page,
///   which causes page splits and fragmentation.</item>
///   <item><see cref="SqlServerSequential"/>: increasing in SQL Server's sort order (it compares bytes
///   10-15 first). This is the same layout EF Core's SequentialGuidValueGenerator uses.</item>
///   <item><see cref="Version7"/>: <see cref="Guid.CreateVersion7()"/>. Time-ordered as a string or by
///   .NET comparison, but the timestamp sits in the first bytes, which SQL Server compares last.
///   As a clustered key in SQL Server it behaves almost like a random Guid.</item>
/// </list>
/// </summary>
public static class GuidGenerators
{
    private static long _counter = DateTime.UtcNow.Ticks;

    public static Guid Random() => Guid.NewGuid();

    public static Guid Version7() => Guid.CreateVersion7();

    public static Guid SqlServerSequential()
    {
        Span<byte> guidBytes = stackalloc byte[16];
        Guid.NewGuid().TryWriteBytes(guidBytes);

        var counter = Interlocked.Increment(ref _counter);
        Span<byte> counterBytes = stackalloc byte[8];
        BitConverter.TryWriteBytes(counterBytes, counter);
        if (!BitConverter.IsLittleEndian)
        {
            counterBytes.Reverse();
        }

        // Put the counter, most significant byte first, into the bytes SQL Server compares first.
        guidBytes[08] = counterBytes[1];
        guidBytes[09] = counterBytes[0];
        guidBytes[10] = counterBytes[7];
        guidBytes[11] = counterBytes[6];
        guidBytes[12] = counterBytes[5];
        guidBytes[13] = counterBytes[4];
        guidBytes[14] = counterBytes[3];
        guidBytes[15] = counterBytes[2];

        return new Guid(guidBytes);
    }
}
