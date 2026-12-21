using ArchEntity = Arch.Core.Entity;

namespace GlimmerWorks.Core.World.Ecs;

/// <summary>
/// <para>Entity</para>
/// <para>游戏实体</para>
/// </summary>
public sealed class Entity
{
    /// <summary>
    /// <para>The underlying Arch entity handle.</para>
    /// <para>底层 Arch 实体句柄。</para>
    /// </summary>
    internal ArchEntity Handle { get; }

    internal Entity(ArchEntity handle)
    {
        Handle = handle;
    }
}