using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Items;
using AppContext = GlimmerWorks.Engine.AppContext;

namespace GlimmerWorks.Game.World;

/// <summary>
/// <para>GameWorldContext</para>
/// <para>游戏层世界上下文，额外持有跨 Tick/渲染线程的渲染快照。</para>
/// </summary>
public sealed class GameWorldContext : WorldContext
{
    public GameWorldContext(WorldSettings worldSettings, AppContext appContext,
        DimensionResource dimensionResource)
        : base(worldSettings, appContext, dimensionResource)
    {
    }

    public RenderSnapshotState RenderSnapshot { get; } = new();

    /// <summary>
    /// <para>The player's item inventory for this world.</para>
    /// <para>当前世界的玩家物品栏。</para>
    /// </summary>
    public PlayerInventory Inventory { get; } = new();

    /// <summary>
    /// <para>The player entity created by the scene.</para>
    /// <para>场景创建的玩家实体。</para>
    /// </summary>
    public Entity? PlayerEntity { get; set; }

    /// <summary>
    /// <para>The camera entity created by the scene.</para>
    /// <para>场景创建的相机实体。</para>
    /// </summary>
    public Entity? CameraEntity { get; set; }
}
