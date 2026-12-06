using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World.Structures;

namespace GlimmerWorks.Engine.World.Terrain;

/// <summary>
/// <para>Terrain</para>
/// <para>地形</para>
/// </summary>
public class TerrainSet
{
    private readonly TerrainTile[] _terrainTiles =
        new TerrainTile[EngineConstant.TerrainSetTileCount];

    private readonly Dictionary<ChunkVertexVector, List<StructurePlacement>> _structureTiles = [];

    /// <summary>
    /// <para>Read-only view of all terrain tiles, indexed by <c>y * TerrainSetEdgeTiles + x</c>.</para>
    /// <para>所有地形格的只读视图，索引为 <c>y * TerrainSetEdgeTiles + x</c>。</para>
    /// </summary>
    public ReadOnlySpan<TerrainTile> TerrainTiles => _terrainTiles;

    public void SetTerrainTile(uint index, TerrainTile terrainTile)
    {
        _terrainTiles[index] = terrainTile;
    }

    public void SetTerrainTile(TerrainRelativeVector terrainRelativeVector, TerrainTile terrainTile)
    {
        _terrainTiles[terrainRelativeVector.ToTerrainTileIndex()] = terrainTile;
    }

    public void SetTerrainTile(TileVector tileVector, TerrainTile terrainTile)
    {
        _terrainTiles[tileVector.ToTerrainTileIndex()] = terrainTile;
    }

    public TerrainTile GetTerrainTile(TerrainRelativeVector terrainRelativeVector)
    {
        return _terrainTiles[terrainRelativeVector.ToTerrainTileIndex()];
    }

    public TerrainTile GetTerrainTile(TileVector tileVector)
    {
        return _terrainTiles[tileVector.ToTerrainTileIndex()];
    }

    public TerrainTile GetTerrainTile(int index)
    {
        return _terrainTiles[index];
    }

    /// <summary>
    /// <para>Add one structure tile at an absolute world tile position.</para>
    /// <para>在绝对世界瓦片坐标处添加一个结构瓦片。</para>
    /// </summary>
    public void AddStructureTile(StructurePlacement placement)
    {
        var chunkVertex = placement.Position.ToChunkVertex();
        if (!_structureTiles.TryGetValue(chunkVertex, out var tiles))
        {
            tiles = [];
            _structureTiles[chunkVertex] = tiles;
        }

        tiles.Add(placement);
    }

    /// <summary>
    /// <para>Get the structure tiles that belong to a chunk.</para>
    /// <para>获取属于指定区块的结构瓦片。</para>
    /// </summary>
    public IReadOnlyList<StructurePlacement> GetStructureTiles(ChunkVertexVector chunkVertex)
    {
        return _structureTiles.TryGetValue(chunkVertex, out var tiles)
            ? tiles
            : Array.Empty<StructurePlacement>();
    }
}