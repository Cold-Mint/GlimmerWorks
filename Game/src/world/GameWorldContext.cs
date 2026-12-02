using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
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
}
