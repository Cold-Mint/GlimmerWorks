using GlimmerWorks.Shared.Resources;

namespace GlimmerWorks.Core.World.Terrains;

/// <summary>
/// <para>Terrain tile pieces</para>
/// <para>地形的瓦片</para>
/// </summary>
public record struct TerrainTile(TerrainType TerrainType, ResourceRef? ResourceRef);