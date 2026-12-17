using System.Numerics;
using GlimmerWorks.Core.World.Ecs;

namespace GlimmerWorks.Visual.Ecs.Components;

/// <summary>
/// <para>
/// A projectile waiting for its spawn delay before gaining velocity, projectile logic and
/// rendering components.
/// </para>
/// <para>
/// 等待生成延迟结束后才获得速度、抛射体逻辑与渲染组件的抛射体。
/// </para>
/// </summary>
public struct DelayedProjectileSpawnComponent : IComponent
{
    /// <summary>
    /// <para>Remaining delay in simulation ticks.</para>
    /// <para>剩余生成延迟 Tick 数。</para>
    /// </summary>
    public int RemainingTicks { get; set; }

    /// <summary>
    /// <para>Velocity applied when the projectile spawns.</para>
    /// <para>抛射体生成时应用的速度。</para>
    /// </summary>
    public Vector2 Velocity { get; set; }

    /// <summary>
    /// <para>Projectile component applied when the projectile spawns.</para>
    /// <para>抛射体生成时挂载的抛射体组件。</para>
    /// </summary>
    public ProjectileComponent Projectile { get; set; }

    /// <summary>
    /// <para>Sprite component applied when the projectile spawns.</para>
    /// <para>抛射体生成时挂载的精灵组件。</para>
    /// </summary>
    public SpriteComponent Sprite { get; set; }
}
