using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.World;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>Per-world storage for chests and crafting stations.</para>
/// <para>世界内箱子与加工站的存储容器。</para>
/// </summary>
public sealed class ContainerComponent(GameWorldContext world)
{
    private readonly object _sync = new();
    private readonly Dictionary<TileVector, StationStorage> _containers = [];

    /// <summary>
    /// <para>Get the station storage at a tile, creating it from the station zones when needed.</para>
    /// <para>获取某个瓦片上的加工站存储；不存在或加工站类型变化时按存储区重新创建。</para>
    /// </summary>
    public StationStorage GetOrCreate(TileVector tile, StationResource station)
    {
        var zones = station.GetEffectiveZones();
        lock (_sync)
        {
            if (_containers.TryGetValue(tile, out var existing) &&
                ReferenceEquals(existing.Definition, station) &&
                existing.HasSameLayout(zones))
            {
                return existing;
            }

            var container = CreateStorage(station, zones);
            _containers[tile] = container;
            return container;
        }
    }

    /// <summary>
    /// <para>Get an existing station storage, or <c>null</c> when the tile never had one.</para>
    /// <para>获取已有加工站存储；该瓦片从未创建过存储时返回 <c>null</c>。</para>
    /// </summary>
    public StationStorage? Get(TileVector tile)
    {
        lock (_sync)
        {
            return _containers.GetValueOrDefault(tile);
        }
    }

    /// <summary>
    /// <para>Capture every placed container, including its station definition and raw slots.</para>
    /// <para>捕获所有已放置的容器，包括加工站定义和原始槽位。</para>
    /// </summary>
    public IReadOnlyList<ContainerSnapshot> CaptureSnapshot()
    {
        lock (_sync)
        {
            var result = new List<ContainerSnapshot>(_containers.Count);
            foreach (var (tile, storage) in _containers)
            {
                result.Add(new ContainerSnapshot
                {
                    Tile = tile,
                    Station = storage.Definition,
                    Slots = storage is RefactorStationStorage refactor
                        ? refactor.CreateSaveSnapshot()
                        : storage.GetSlotSnapshot()
                });
            }

            return result;
        }
    }

    /// <summary>
    /// <para>Replace every runtime container with the captured snapshots.</para>
    /// <para>用捕获的容器快照替换当前世界的所有运行时容器。</para>
    /// </summary>
    public void RestoreSnapshot(IReadOnlyList<ContainerSnapshot> snapshots)
    {
        lock (_sync)
        {
            _containers.Clear();
            foreach (var snapshot in snapshots)
            {
                var zones = snapshot.Station.GetEffectiveZones();
                var storage = CreateStorage(snapshot.Station, zones);
                storage.RestoreSnapshot(snapshot.Slots);
                _containers[snapshot.Tile] = storage;
            }
        }
    }

    private StationStorage CreateStorage(StationResource station,
        IReadOnlyList<StationZoneResource> zones)
    {
        var appContext = (GameAppContext)world.AppContext;
        return station.IsRefactor
            ? new RefactorStationStorage(station, zones, appContext)
            : new StationStorage(station, zones, appContext);
    }
}

/// <summary>
/// <para>A runtime snapshot of one placed item container.</para>
/// <para>一个已放置物品容器的运行时快照。</para>
/// </summary>
public sealed class ContainerSnapshot
{
    /// <summary>
    /// <para>The tile position of the container.</para>
    /// <para>容器所在的瓦片坐标。</para>
    /// </summary>
    public TileVector Tile { get; init; }

    /// <summary>
    /// <para>The station definition that owns this container.</para>
    /// <para>拥有该容器的加工站定义。</para>
    /// </summary>
    public StationResource Station { get; init; } = null!;

    /// <summary>
    /// <para>The raw slot contents captured from the container.</para>
    /// <para>从容器捕获的原始槽位内容。</para>
    /// </summary>
    public IReadOnlyList<BaseItem?> Slots { get; init; } = [];
}
