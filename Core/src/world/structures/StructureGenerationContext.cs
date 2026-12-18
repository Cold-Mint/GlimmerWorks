using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Terrain;
using GlimmerWorks.Core.World.Runtime;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Structures;

/// <summary>
/// <para>Read-only context shared by structure generators and placement conditions.</para>
/// <para>结构生成器与放置条件共享的只读上下文。</para>
/// </summary>
public sealed class StructureGenerationContext(
    TerrainSet terrainSet,
    TerrainVertexVector terrainVertexVector,
    DimensionResource dimension,
    WorldSettings worldSettings)
{
    /// <summary>
    /// <para>The terrain set that owns the structure origins.</para>
    /// <para>承载结构原点的地形集合。</para>
    /// </summary>
    public TerrainSet TerrainSet { get; } = terrainSet;

    /// <summary>
    /// <para>The bottom-left vertex of the terrain set, in world tiles.</para>
    /// <para>地形集合左下角的世界瓦片坐标。</para>
    /// </summary>
    public TerrainVertexVector TerrainVertexVector { get; } = terrainVertexVector;

    /// <summary>
    /// <para>The dimension being generated.</para>
    /// <para>当前正在生成的维度。</para>
    /// </summary>
    public DimensionResource Dimension { get; } = dimension;

    /// <summary>
    /// <para>World settings, including the seed and height.</para>
    /// <para>世界设置，包括种子和高度。</para>
    /// </summary>
    public WorldSettings WorldSettings { get; } = worldSettings;

    /// <summary>
    /// <para>The world seed.</para>
    /// <para>世界种子。</para>
    /// </summary>
    public int WorldSeed => WorldSettings.Seed;

    /// <summary>
    /// <para>Try to read a terrain tile by world tile coordinate.</para>
    /// <para>按世界瓦片坐标读取地形格。</para>
    /// </summary>
    public bool TryGetTerrainTile(TileVector worldTile, out TerrainTile terrainTile)
    {
        var localX = worldTile.X - TerrainVertexVector.X;
        var localY = worldTile.Y - TerrainVertexVector.Y;
        if (localX < 0 || localX >= EngineConstant.TerrainSetEdgeTiles ||
            localY < 0 || localY >= EngineConstant.TerrainSetEdgeTiles)
        {
            terrainTile = default;
            return false;
        }

        terrainTile = TerrainSet.GetTerrainTile(
            new TerrainRelativeVector((uint)localX, (uint)localY));
        return true;
    }
}
