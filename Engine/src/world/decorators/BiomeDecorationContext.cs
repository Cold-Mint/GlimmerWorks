using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Generator;
using GlimmerWorks.Engine.World.Terrain;

namespace GlimmerWorks.Engine.World.Decorators;

/// <summary>
/// <para>Shared read-only context for biome decoration.</para>
/// <para>生物群系装饰使用的共享只读上下文。</para>
/// </summary>
public sealed class BiomeDecorationContext(
    Chunk chunk,
    ChunkVertexVector chunkVertexVector,
    TerrainSet terrainSet,
    DimensionResource dimensionResource,
    DataRepository dataRepository,
    WorldSettings worldSettings)
{
    internal Chunk Chunk { get; } = chunk;

    public ChunkVertexVector ChunkVertexVector { get; } = chunkVertexVector;

    public TerrainSet TerrainSet { get; } = terrainSet;

    public DimensionResource DimensionResource { get; } = dimensionResource;

    public DataRepository DataRepository { get; } = dataRepository;

    public WorldSettings WorldSettings { get; } = worldSettings;

    /// <summary>
    /// <para>Get the terrain tile at a chunk-local coordinate.</para>
    /// <para>获取区块局部坐标对应的地形格。</para>
    /// </summary>
    /// <param name="localX"></param>
    /// <param name="localY"></param>
    /// <returns></returns>
    public TerrainTile GetTerrainTile(int localX, int localY)
    {
        var chunkRelativeVector = new ChunkRelativeVector((uint)localX, (uint)localY);
        var terrainRelativeVector = ChunkVertexVector.ToTerrainRelative(chunkRelativeVector);
        return TerrainSet.GetTerrainTile(terrainRelativeVector);
    }
}
