using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Engine.Items;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>A dropped item entity waiting to be picked up.</para>
/// <para>等待被捡起的掉落物实体。</para>
/// </summary>
public struct DroppedItemComponent : IComponent
{
    /// <summary>
    /// <para>The item stack carried by this drop.</para>
    /// <para>掉落物携带的物品实例。</para>
    /// </summary>
    public ItemStack Stack { get; set; }

    /// <summary>
    /// <para>Seconds before the drop can be picked up.</para>
    /// <para>允许捡起前的延迟秒数。</para>
    /// </summary>
    public float PickupDelaySeconds { get; set; }

    /// <summary>
    /// <para>Distance in tiles at which the player automatically picks it up.</para>
    /// <para>玩家自动拾取的距离（瓦片）。</para>
    /// </summary>
    public float PickupRadiusTiles { get; set; }

    /// <summary>
    /// <para>Time since the drop was created.</para>
    /// <para>掉落物存在时间。</para>
    /// </summary>
    public float AgeSeconds { get; set; }

    /// <summary>
    /// <para>Maximum lifetime in seconds.</para>
    /// <para>最大存在时间（秒）。</para>
    /// </summary>
    public float LifetimeSeconds { get; set; }
}
