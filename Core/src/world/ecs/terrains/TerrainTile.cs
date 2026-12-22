using GlimmerWorks.Core.Mods;

namespace GlimmerWorks.Core.World.Ecs.terrains;

/// <summary>
/// <para>Terrain tile pieces</para>
/// <para>地形的瓦片块</para>
/// </summary>
public class TerrainTile
{
    public TerrainType TerrainType { get; set; } = TerrainType.Void;
    
    /// <summary>
    /// <para>If the type is a structure, this resource reference refers to the tile of the structure; if it is a biome, it refers to the biome resource.</para>
    /// <para>如果类型是结构，那么此资源引用表示结构的瓦片，如果是生物群系，那么指向生物群系资源。</para>
    /// </summary>
    public ResourceRef? ResourceRef { get; set; }
}