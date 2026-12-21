using GlimmerWorks.Core.World.Ecs;

namespace GlimmerWorks.Core.Contexts;

public class WorldContext
{
    public Archive.Archive Archive { get; }

    public AppContext AppContext { get; }

    public EntityManager EntityManager { get; } = new();

    public SystemScheduler SystemScheduler { get; }

    /// <summary>
    /// <para>WorldContext</para>
    /// <para>世界上下文</para>
    /// </summary>
    /// <param name="appContext"></param>
    /// <param name="archive"></param>
    public WorldContext(AppContext appContext, Archive.Archive archive)
    {
        AppContext = appContext;
        Archive = archive;
        SystemScheduler = new SystemScheduler(appContext);
        appContext.GameTick.OnTick += OnTick;
    }

    private void OnTick(long deltaMs, long globalTick)
    {
        SystemScheduler.NeedActivate(this);
        foreach (var system in SystemScheduler.GetActivatedSystemList())
        {
            system.OnTick(deltaMs, globalTick);
        }
    }
}