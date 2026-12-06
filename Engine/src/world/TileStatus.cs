using GlimmerWorks.Engine.Math;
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

    /// <summary>
    /// <para>The resolved per-side collision mask. It is filled together with <see cref="TileResource"/>.</para>
    /// <para>解析后的逐面碰撞掩码，与 <see cref="TileResource"/> 同时填充。</para>
    /// </summary>
    public TileCollisionMask CollisionMask { get; set; }

    /// <summary>
    /// <para>Whether this cell is part of a multi-cell tile.</para>
    /// <para>该格子是否属于一个多格瓦片。</para>
    /// </summary>
    public bool IsLargeTilePart { get; set; }

    /// <summary>
    /// <para>The bottom-left origin of the multi-cell tile that owns this cell.</para>
    /// <para>拥有该格子的多格瓦片左下角原点。</para>
    /// </summary>
    public TileVector LargeTileOrigin { get; set; }
}
