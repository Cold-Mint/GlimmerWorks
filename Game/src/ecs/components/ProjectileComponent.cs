using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>A simple ranged projectile that damages the first creature it hits.</para>
/// <para>一个简单的远程弹丸，命中第一个生物时造成伤害。</para>
/// </summary>
public struct ProjectileComponent : IComponent
{
    public Entity Owner { get; set; }

    public float Damage { get; set; }

    public float RemainingSeconds { get; set; }

    public float Radius { get; set; }
}
