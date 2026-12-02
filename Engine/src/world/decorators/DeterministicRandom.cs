namespace GlimmerWorks.Engine.World.Decorators;

/// <summary>
/// <para>Stable, position-based random selection. The same world seed and cell always produce the same result.</para>
/// <para>稳定的基于位置的随机选择。相同世界种子和格子永远得到相同结果。</para>
/// </summary>
public static class DeterministicRandom
{
    private const ulong FnvOffsetBasis = 14695981039346656037UL;
    private const ulong FnvPrime = 1099511628211UL;

    /// <summary>
    /// <para>Stable FNV-1a hash of a string. Unlike string.GetHashCode it is not randomized per process.</para>
    /// <para>稳定的字符串 FNV-1a 哈希，不会像 string.GetHashCode 那样随进程随机化。</para>
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    public static ulong HashString(string value)
    {
        var hash = FnvOffsetBasis;
        foreach (var character in value)
        {
            hash ^= character;
            hash *= FnvPrime;
        }

        return hash;
    }

    /// <summary>
    /// <para>Select an index in [0, count) using the world seed and the cell's world position.</para>
    /// <para>根据世界种子和格子的世界坐标选择 [0, count) 内的索引。</para>
    /// </summary>
    /// <param name="count"></param>
    /// <param name="worldSeed"></param>
    /// <param name="chunkX"></param>
    /// <param name="chunkY"></param>
    /// <param name="localX"></param>
    /// <param name="localY"></param>
    /// <param name="tileLayerType"></param>
    /// <param name="decoratorSeed"></param>
    /// <returns></returns>
    public static int NextIndex(int count, int worldSeed, int chunkX, int chunkY, int localX, int localY,
        int tileLayerType, ulong decoratorSeed)
    {
        if (count <= 0)
        {
            return -1;
        }

        var worldX = chunkX + localX;
        var worldY = chunkY + localY;

        var hash = (ulong)(uint)worldSeed;
        hash = Mix(hash ^ (ulong)(uint)worldX);
        hash = Mix(hash ^ (ulong)(uint)worldY);
        hash = Mix(hash ^ (ulong)(uint)tileLayerType);
        hash = Mix(hash ^ decoratorSeed);
        return (int)(hash % (ulong)count);
    }

    /// <summary>
    /// <para>SplitMix64 finalizer.</para>
    /// <para>SplitMix64 混合函数。</para>
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    private static ulong Mix(ulong value)
    {
        value += 0x9E3779B97F4A7C15UL;
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }
}
