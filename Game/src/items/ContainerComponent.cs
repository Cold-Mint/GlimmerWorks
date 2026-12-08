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

            var container = new StationStorage(station, zones, (GameAppContext)world.AppContext);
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
}
