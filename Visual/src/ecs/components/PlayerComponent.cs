using GlimmerWorks.Core.World.Ecs;

namespace GlimmerWorks.Visual.Ecs.Components;

/// <summary>
/// <para>
/// Marks an entity as having the player controller. Shared creature data such as health,
/// movement and body size lives in <see cref="MobComponent"/>.
/// </para>
/// <para>
/// 标记实体拥有玩家控制器。生命值、移动和碰撞体等共享生物数据位于
/// <see cref="MobComponent"/>。
/// </para>
/// </summary>
public struct PlayerComponent : IComponent
{
}
