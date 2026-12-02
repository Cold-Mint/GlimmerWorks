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
    
    /// <summary>
    /// <para>The tile reference used while generating and decorating the chunk.</para>
    /// <para>区块生成与装饰阶段使用的瓦片引用。</para>
    /// </summary>
    public ResourceRef TileResourceRef = new();

    /// <summary>
    /// <para>The resolved tile resource. It is filled once at the end of chunk generation.</para>
    /// <para>解析后的瓦片资源。在区块生成最后阶段统一填充。</para>
    /// </summary>
    public TileResource? TileResource { get; set; }
}
