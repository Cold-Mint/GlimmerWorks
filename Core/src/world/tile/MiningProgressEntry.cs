using GlimmerWorks.Core.Math;

namespace GlimmerWorks.Core.World.Tile;

/// <summary>
/// <para>Accumulated mining damage for one tile layer.</para>
/// <para>某个瓦片图层已累积的挖掘伤害。</para>
/// </summary>
public readonly record struct MiningProgressEntry(TileVector Tile, TileLayerTypes Layer, float Progress);
