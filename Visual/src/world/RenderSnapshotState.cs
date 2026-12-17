namespace GlimmerWorks.Visual.World;

/// <summary>
/// <para>RenderSnapshotState</para>
/// <para>线程安全的渲染快照发布器。Tick 线程写入，渲染线程读取最新快照。</para>
/// </summary>
public sealed class RenderSnapshotState
{
    private RenderFrameSnapshot _current = RenderFrameSnapshot.Empty;

    public RenderFrameSnapshot Current => Volatile.Read(ref _current);

    public void Publish(RenderFrameSnapshot snapshot)
    {
        Volatile.Write(ref _current, snapshot);
    }
}
