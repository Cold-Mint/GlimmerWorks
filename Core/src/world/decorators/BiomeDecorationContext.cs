using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Generator;
using GlimmerWorks.Core.World.Noise;
using GlimmerWorks.Core.World.Terrain;
using GlimmerWorks.Core.World.Runtime;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Decorators;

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

    private readonly Dictionary<int, int> _surfaceHeightCache = [];
    private NoiseSampler? _elevationSampler;

    /// <summary>
    /// <para>
    /// Resolve the generated surface height for a world X coordinate using the dimension's
    /// elevation noise. This mirrors TerrainGenerator and lets decorators compute depth.
    /// </para>
    /// <para>
    /// 使用维度高度噪声计算某个世界 X 坐标的地表高度，与 TerrainGenerator 保持一致，
    /// 供装饰器计算深度使用。
    /// </para>
    /// </summary>
    public int GetSurfaceHeight(int worldX)
    {
        if (_surfaceHeightCache.TryGetValue(worldX, out var cached))
        {
            return cached;
        }

        _elevationSampler ??= CreateElevationSampler();
        var ratio = _elevationSampler.SampleNormalized(worldX, 0);
        var surfaceHeight = (int)(
            WorldSettings.Height * DimensionResource.MinPeakRatio +
            WorldSettings.Height *
            (DimensionResource.MaxPeakRatio - DimensionResource.MinPeakRatio) *
            ratio);
        _surfaceHeightCache[worldX] = surfaceHeight;
        return surfaceHeight;
    }

    /// <summary>
    /// <para>Normalized depth below the surface: 0 at the surface and 1 at the world bottom.</para>
    /// <para>归一化地表下深度：地表为 0，世界底部为 1。</para>
    /// </summary>
    public float GetNormalizedDepth(int worldX, int worldY)
    {
        var surfaceHeight = GetSurfaceHeight(worldX);
        if (surfaceHeight <= 0)
        {
            return 0.0F;
        }

        return System.Math.Clamp((surfaceHeight - worldY) / (float)surfaceHeight, 0.0F, 1.0F);
    }

    private NoiseSampler CreateElevationSampler()
    {
        var noiseResource = DataRepository.Get<NoiseResource>(DimensionResource.ElevationNoise);
        noiseResource ??= new NoiseResource();
        return NoiseSampler.Create(noiseResource, WorldSettings.Seed);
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
        var chunkRelativeVector = new ChunkRelativeVector((uint)localX, (uint)localY);
        var terrainRelativeVector = ChunkVertexVector.ToTerrainRelative(chunkRelativeVector);
        return TerrainSet.GetTerrainTile(terrainRelativeVector);
    }

    /// <summary>
    /// <para>
    /// Get the terrain tile at a chunk-local position plus an offset. The lookup may cross
    /// chunk borders, but stays inside the current terrain set. Returns null outside it.
    /// </para>
    /// <para>
    /// 获取区块局部坐标加偏移后的地形格。可以跨区块，但必须位于当前地形集合内。
    /// 超出地形集合时返回 null。
    /// </para>
    /// </summary>
    public TerrainTile? GetTerrainTileAtOffset(int localX, int localY, int offsetX, int offsetY)
    {
        var worldX = ChunkVertexVector.X + localX + offsetX;
        var worldY = ChunkVertexVector.Y + localY + offsetY;
        var terrainVertex = ChunkVertexVector.ToTerrainVertex();
        var maxX = terrainVertex.X + EngineConstant.TerrainSetEdgeTiles;
        var maxY = terrainVertex.Y + EngineConstant.TerrainSetEdgeTiles;
        if (worldX < terrainVertex.X || worldX >= maxX ||
            worldY < terrainVertex.Y || worldY >= maxY)
        {
            return null;
        }

        return TerrainSet.GetTerrainTile(new TileVector(worldX, worldY));
    }
}
