using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Terrain;

namespace GlimmerWorks.Engine.World;

/// <summary>
/// <para>TileStatus</para>
/// <para>瓦片状态</para>
/// </summary>
public class TileStatus
{
    public TerrainType TerrainType { get; set; } = TerrainType.Air;
    public BiomeResource? BiomeResource { get; set; }
    
    public ResourceRef TileResourceRef = new();
    
}
