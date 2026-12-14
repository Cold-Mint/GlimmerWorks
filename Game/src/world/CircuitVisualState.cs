using GlimmerWorks.Engine.World.Circuits;

namespace GlimmerWorks.Game.World;

/// <summary>
/// <para>Thread-safe publisher for the latest circuit visual state.</para>
/// <para>最新电路视觉状态的线程安全发布器。</para>
/// </summary>
public sealed class CircuitVisualState
{
    private CircuitFrameSnapshot _current = CircuitFrameSnapshot.Empty;

    /// <summary>
    /// <para>The latest immutable circuit snapshot.</para>
    /// <para>最近一次不可变电路快照。</para>
    /// </summary>
    public CircuitFrameSnapshot Current => Volatile.Read(ref _current);

    /// <summary>
    /// <para>Publish a new snapshot for the render thread.</para>
    /// <para>向渲染线程发布新快照。</para>
    /// </summary>
    public void Publish(CircuitFrameSnapshot snapshot)
    {
        Volatile.Write(ref _current, snapshot);
    }
}
