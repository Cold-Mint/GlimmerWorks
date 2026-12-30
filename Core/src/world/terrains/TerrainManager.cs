using GlimmerWorks.Core.Math;

namespace GlimmerWorks.Core.World.Terrains;

/// <summary>
/// <para>Terrain manager</para>
/// <para>地形生成器</para>
/// </summary>
public class TerrainManager
{
    private readonly Dictionary<TerrainVertexVector, TerrainBlock> _terrains = [];

    /// <summary>
    /// <para>activeTerrain</para>
    /// <para>本 tick 仍活跃的地形</para>
    /// </summary>
    private readonly HashSet<TerrainVertexVector> _activeTerrain = [];

    private readonly LoadedDimension _loadedDimension;

    internal TerrainManager(LoadedDimension loadedDimension)
    {
        _loadedDimension = loadedDimension;
    }

    /// <summary>
    /// <para>BeginTick</para>
    /// <para>开始新的 tick，清空上一 tick 的活跃标记</para>
    /// </summary>
    public void BeginTick()
    {
        _activeTerrain.Clear();
    }

    /// <summary>
    /// <para>ContainsTerrainBlock</para>
    /// <para>是否包含某个地形块</para>
    /// </summary>
    /// <param name="terrainVertexVector"></param>
    /// <returns></returns>
    public bool ContainsTerrainBlock(TerrainVertexVector terrainVertexVector)
    {
        return _terrains.ContainsKey(terrainVertexVector);
    }

    /// <summary>
    /// <para>LoadTerrainBlock</para>
    /// <para>加载地形块</para>
    /// </summary>
    /// <param name="terrainVertexVector"></param>
    /// <returns></returns>
    public TerrainBlock LoadTerrainBlock(TerrainVertexVector terrainVertexVector)
    {
        _activeTerrain.Add(terrainVertexVector);
        if (_terrains.TryGetValue(terrainVertexVector, out var terrainBlock))
        {
            return terrainBlock;
        }

        var generatedTerrainBlock = TerrainGenerator.Generate(_loadedDimension, terrainVertexVector);
        _terrains[terrainVertexVector] = generatedTerrainBlock;
        return generatedTerrainBlock;
    }

    /// <summary>
    /// <para>ClearInactiveTerrain</para>
    /// <para>清理本 tick 不再活跃的地形</para>
    /// </summary>
    public void ClearInactiveTerrain()
    {
        var inactiveTerrain = _terrains.Keys
            .Where(terrainVertexVector => !_activeTerrain.Contains(terrainVertexVector))
            .ToList();
        foreach (var terrainVertexVector in inactiveTerrain)
        {
            _terrains.Remove(terrainVertexVector);
        }
    }
}