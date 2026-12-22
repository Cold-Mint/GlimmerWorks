using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World;
using GlimmerWorks.Core.World.Ecs;

namespace GlimmerWorks.Core.Contexts;

public class WorldContext
{
    public Archive.Archive Archive { get; }

    public AppContext AppContext { get; }

    private readonly Dictionary<string, LoadedDimension> _dimensionMap = [];
    private readonly List<LoadedDimension> _loadedDimensions = [];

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
        SystemScheduler.Attach(this);
        appContext.GameTick.OnTick += OnTick;
    }

    /// <summary>
    /// <para>LoadDimension</para>
    /// <para>加载维度</para>
    /// </summary>
    /// <param name="dimensionResource"></param>
    /// <returns></returns>
    public string LoadDimension(DimensionResource dimensionResource)
    {
        var uniqueId = dimensionResource.GetUniqueId<DimensionResource>();
        if (!_dimensionMap.ContainsKey(uniqueId))
        {
            var loadedDimension = new LoadedDimension(dimensionResource);
            _loadedDimensions.Add(loadedDimension);
            _dimensionMap[uniqueId] = loadedDimension;
        }

        return uniqueId;
    }

    /// <summary>
    /// <para>GetLoadedDimensions</para>
    /// <para>获取加载的维度</para>
    /// </summary>
    /// <returns></returns>
    public IReadOnlyList<LoadedDimension> GetLoadedDimensions()
    {
        return _loadedDimensions;
    }

    /// <summary>
    /// <para>GetDimension</para>
    /// <para>获取维度</para>
    /// </summary>
    /// <param name="uniqueId"></param>
    /// <returns></returns>
    public LoadedDimension? GetDimension(string uniqueId)
    {
        return _dimensionMap.GetValueOrDefault(uniqueId);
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