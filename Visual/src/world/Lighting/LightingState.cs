namespace GlimmerWorks.Visual.World.Lighting;

/// <summary>
/// <para>
/// Thread-safe publisher for the latest light frame. The tick thread writes, the
/// render thread reads a stable snapshot.
/// </para>
/// <para>
/// 最新光照帧的线程安全发布器。Tick 线程写入，渲染线程读取稳定快照。
/// </para>
/// </summary>
public sealed class LightingState
{
    private LightFrameSnapshot _current = LightFrameSnapshot.Empty;

    /// <summary>
    /// <para>The latest published light frame.</para>
    /// <para>最近发布的光照帧。</para>
    /// </summary>
    public LightFrameSnapshot Current => Volatile.Read(ref _current);

    /// <summary>
    /// <para>Publish a new light frame.</para>
    /// <para>发布新的光照帧。</para>
    /// </summary>
    public void Publish(LightFrameSnapshot snapshot)
    {
        Volatile.Write(ref _current, snapshot);
    }

    /// <summary>
    /// <para>Timing and size information for the debug panel.</para>
    /// <para>供调试面板使用的耗时与尺寸信息。</para>
    /// </summary>
    public double LastRebuildMilliseconds { get; set; }

    /// <summary>
    /// <para>The average rebuild time since the lighting system started.</para>
    /// <para>光照系统启动以来的平均重算耗时。</para>
    /// </summary>
    public double AverageRebuildMilliseconds { get; set; }

    /// <summary>
    /// <para>The number of cells in the last light grid.</para>
    /// <para>上一次光照网格的格子数。</para>
    /// </summary>
    public int LastCellCount { get; set; }

    /// <summary>
    /// <para>The normalized time of day used by the last rebuild.</para>
    /// <para>上次重算使用的归一化一天中的时间。</para>
    /// </summary>
    public float TimeOfDay { get; set; }
}
