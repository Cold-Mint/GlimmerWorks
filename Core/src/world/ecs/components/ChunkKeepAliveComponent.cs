using GlimmerWorks.Core.Math;

namespace GlimmerWorks.Core.World.Ecs.components;

/// <summary>
/// <para>Chunk Keep-Alive Component</para>
/// <para>区块保活组件</para>
/// </summary>
public struct ChunkKeepAliveComponent : IComponent
{
    /// <summary>
    /// <para>Rect</para>
    /// <para>矩形</para>
    /// </summary>
    public Rect Rect { get; set; }
}