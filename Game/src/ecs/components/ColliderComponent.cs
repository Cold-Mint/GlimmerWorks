using System.Numerics;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>
/// The axis-aligned collision body of an entity. It is separate from
/// <see cref="CreatureComponent"/> so non-creature entities can also expose a body
/// and so item use, movement and overlays can share the same collision source.
/// </para>
/// <para>
/// 实体的轴对齐碰撞体。它与 <see cref="CreatureComponent"/> 分离，因此非生物实体也能
/// 拥有碰撞体，物品使用、移动和覆盖层可以共用同一份碰撞数据。
/// </para>
/// </summary>
public struct ColliderComponent : IComponent
{
    /// <summary>
    /// <para>The full width and height of the collider in pixels.</para>
    /// <para>碰撞体的完整宽高（像素）。</para>
    /// </summary>
    public Size Size { get; set; }

    /// <summary>
    /// <para>Offset from the entity transform position.</para>
    /// <para>相对于实体变换位置的偏移。</para>
    /// </summary>
    public Vector2 Offset { get; set; }

    /// <summary>
    /// <para>Build a world-space collider at the given transform position.</para>
    /// <para>在指定变换位置构建世界空间碰撞体。</para>
    /// </summary>
    public readonly BodyCollider ToBodyCollider(Vector2 position)
    {
        return new BodyCollider(position + Offset, Size);
    }
}
