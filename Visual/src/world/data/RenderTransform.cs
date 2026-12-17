using System.Numerics;

namespace GlimmerWorks.Visual.World.Data;

/// <summary>
/// <para>RenderFrameSnapshot</para>
/// <para>由 Tick 线程发布、渲染线程只读的一帧插值快照。</para>
/// </summary>
public readonly record struct RenderTransform(Vector2 Previous, Vector2 Current)
{
    public Vector2 Interpolate(float alpha)
    {
        return Vector2.Lerp(Previous, Current, alpha);
    }
}