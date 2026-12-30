namespace GlimmerWorks.Core.World.Terrains;

/// <summary>
/// <para>TerrainBlock</para>
/// <para>地形块</para>
/// </summary>
public class TerrainBlock
{
    internal TerrainBlock()
    {
    }

    private readonly Dictionary<TerrainKey, TerrainTile> _terrainTiles = [];

    public int TerrainTileCount => _terrainTiles.Count;

    /// <summary>
    /// <para>SetTerrainTile</para>
    /// <para>设置某个点的地形瓦片</para>
    /// </summary>
    /// <param name="key"></param>
    /// <param name="terrainTile"></param>
    public void SetTerrainTile(TerrainKey key, TerrainTile terrainTile)
    {
        _terrainTiles[key] = terrainTile;
    }

    /// <summary>
    /// <para>Retrieve the terrain tile at a given location</para>
    /// <para>获取某个位置的地形瓦片</para>
    /// </summary>
    /// <param name="key"></param>
    /// <returns></returns>
    public TerrainTile? GetTerrainTile(TerrainKey key)
    {
        if (_terrainTiles.TryGetValue(key, out var terrainTile))
        {
            return terrainTile;
        }

        return null;
    }
}