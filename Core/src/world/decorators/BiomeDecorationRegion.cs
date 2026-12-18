using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Terrain;
using GlimmerWorks.Core.World.Tile;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Decorators;

/// <summary>
/// <para>The Solid cells of one biome inside one chunk. Writes outside the region are rejected.</para>
/// <para>一个区块内某个生物群系的 Solid 格子。区域外的写入会被拒绝。</para>
/// </summary>
public sealed class BiomeDecorationRegion
{
    private readonly BiomeDecorationContext _context;
    private readonly HashSet<int> _cellIndices = [];

    public BiomeDecorationRegion(BiomeDecorationContext context, BiomeResource biome,
        IEnumerable<ChunkRelativeVector> cells)
    {
        _context = context;
        Biome = biome;
        List<ChunkRelativeVector> cellList = [.. cells];
        Cells = cellList;
        foreach (var cell in cellList)
        {
            _cellIndices.Add(cell.ToChunkTileIndex());
        }
    }

    public BiomeResource Biome { get; }

    public IReadOnlyList<ChunkRelativeVector> Cells { get; }

    /// <summary>
    /// <para>Whether the coordinate belongs to this biome region.</para>
    /// <para>坐标是否属于当前生物群系区域。</para>
    /// </summary>
    /// <param name="localX"></param>
    /// <param name="localY"></param>
    /// <returns></returns>
    public bool Contains(int localX, int localY)
    {
        if (localX is < 0 or >= EngineConstant.ChunkEdgeTiles ||
            localY is < 0 or >= EngineConstant.ChunkEdgeTiles)
        {
            return false;
        }

        return _cellIndices.Contains(new ChunkRelativeVector((uint)localX, (uint)localY).ToChunkTileIndex());
    }

    /// <summary>
    /// <para>Get the terrain tile at a chunk-local coordinate.</para>
    /// <para>获取区块局部坐标对应的地形格。</para>
    /// </summary>
    /// <param name="localX"></param>
    /// <param name="localY"></param>
    /// <returns></returns>
    public TerrainTile GetTerrainTile(int localX, int localY)
    {
        return _context.GetTerrainTile(localX, localY);
    }

    /// <summary>
    /// <para>Get the current tile reference of one layer.</para>
    /// <para>获取指定图层当前的瓦片引用。</para>
    /// </summary>
    /// <param name="tileLayerType"></param>
    /// <param name="localX"></param>
    /// <param name="localY"></param>
    /// <returns></returns>
    public ResourceRef? GetTile(TileLayerTypes tileLayerType, int localX, int localY)
    {
        var chunkRelativeVector = new ChunkRelativeVector((uint)localX, (uint)localY);
        return _context.Chunk.GetTileStatus(tileLayerType, chunkRelativeVector)?.TileResourceRef;
    }

    /// <summary>
    /// <para>Write a tile inside this region. The write is rejected outside the region.</para>
    /// <para>在区域内写入瓦片。区域外写入会被拒绝。</para>
    /// </summary>
    /// <param name="tileLayerType"></param>
    /// <param name="localX"></param>
    /// <param name="localY"></param>
    /// <param name="tile"></param>
    /// <returns></returns>
    public bool SetTile(TileLayerTypes tileLayerType, int localX, int localY, ResourceRef tile)
    {
        var biomeKey = $"{Biome.PackId}:{Biome.ResourceId}";
        if (!Contains(localX, localY))
        {
            LogCat.Warn(
                $"Biome decorator for {biomeKey} attempted to write outside its region at ({localX}, {localY}).");
            return false;
        }

        var terrainTile = GetTerrainTile(localX, localY);
        if (terrainTile.TerrainType != TerrainType.Solid)
        {
            LogCat.Warn(
                $"Biome decorator for {biomeKey} attempted to write to a non-Solid cell at ({localX}, {localY}).");
            return false;
        }

        if (!SameBiome(terrainTile.BiomeResource, Biome))
        {
            LogCat.Warn(
                $"Biome decorator for {biomeKey} attempted to write to another biome at ({localX}, {localY}).");
            return false;
        }

        var chunkRelativeVector = new ChunkRelativeVector((uint)localX, (uint)localY);
        var tileStatus = _context.Chunk.GetTileStatus(tileLayerType, chunkRelativeVector);
        if (tileStatus == null)
        {
            LogCat.Warn(
                $"Biome decorator for {biomeKey} could not find tile status at ({localX}, {localY}).");
            return false;
        }

        _context.Chunk.SetTileStatus(tileLayerType, chunkRelativeVector, tileStatus with
        {
            TileResourceRef = tile.Clone()
        });
        return true;
    }

    private static bool SameBiome(BiomeResource? left, BiomeResource right)
    {
        if (left == null)
        {
            return false;
        }

        return ReferenceEquals(left, right) ||
               (left.PackId == right.PackId && left.ResourceId == right.ResourceId);
    }
}
