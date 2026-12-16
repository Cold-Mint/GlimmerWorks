using GlimmerWorks.Engine.World;

namespace GlimmerWorks.Engine.Items.Abilities;

/// <summary>
/// <para>
/// Engine-layer bridge for querying and detonating runtime projectiles. Implementations
/// live in the game layer where projectile components and explosion effects are defined.
/// </para>
/// <para>
/// 引擎层的抛射体查询与引爆桥接接口。具体实现在定义抛射体组件与爆炸效果的游
/// 戏层。
/// </para>
/// </summary>
public interface IProjectileDetonationService
{
    /// <summary>
    /// <para>Collect runtime projectiles that may be detonated in the given world.</para>
    /// <para>收集指定世界中可被引爆的运行时抛射体。</para>
    /// </summary>
    void QueryProjectiles(WorldContext world, List<DetonatableProjectile> result);

    /// <summary>
    /// <para>Detonate the projectile described by the snapshot.</para>
    /// <para>引爆快照所描述的抛射体。</para>
    /// </summary>
    void Detonate(WorldContext world, DetonatableProjectile projectile);
}