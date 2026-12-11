using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>
/// Marks an entity as having the player controller. Shared creature data such as health,
/// movement and body size lives in <see cref="CreatureComponent"/>.
/// </para>
/// <para>
/// 标记实体拥有玩家控制器。生命值、移动和碰撞体等共享生物数据位于
/// <see cref="CreatureComponent"/>。
/// </para>
/// </summary>
public struct PlayerComponent : IComponent
{
}
