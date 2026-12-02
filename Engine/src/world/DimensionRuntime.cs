using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Decorators;
using GlimmerWorks.Engine.World.Generator;
using GlimmerWorks.Engine.World.Terrain;

namespace GlimmerWorks.Engine.World;

public class DimensionRuntime
{
    private readonly Dictionary<TerrainVertexVector, TerrainSet>
        _terrainSets = new();

    private readonly Dictionary<ChunkVertexVector, Chunk> _chunks = new();
    private readonly object _chunkLock = new();

    private readonly TerrainGenerator _terrainGenerator = new();

    /// <summary>
    /// <para>The vertices of all chunks that are currently loaded.</para>
    /// <para>当前已加载区块的顶点坐标。</para>
    /// </summary>
    public IReadOnlyList<ChunkVertexVector> LoadedChunks
    {
        get
        {
            lock (_chunkLock)
            {
                return _chunks.Keys.ToArray();
            }
        }
    }

    /// <summary>
    /// <para>The number of currently loaded chunks.</para>
    /// <para>当前已加载区块的数量。</para>
    /// </summary>
    public int LoadedChunkCount
    {
        get
        {
            lock (_chunkLock)
            {
                return _chunks.Count;
            }
        }
    }

    /// <summary>
    /// <para>Get a loaded chunk, or <c>null</c> when it is not loaded.</para>
    /// <para>获取已加载的区块；未加载时返回 <c>null</c>。</para>
    /// </summary>
    public Chunk? GetChunk(ChunkVertexVector chunkVertexVector)
    {
        lock (_chunkLock)
        {
            return _chunks.GetValueOrDefault(chunkVertexVector);
        }
    }

    /// <summary>
    /// <para>Unload a chunk and release its data.</para>
    /// <para>卸载区块并释放其数据。</para>
    /// </summary>
    public void UnloadChunk(ChunkVertexVector chunkVertexVector)
    {
        lock (_chunkLock)
        {
            _chunks.Remove(chunkVertexVector);
        }
    }

    public TerrainSet? GenerateTerrain(AppContext appContext,
        DimensionResource dimensionResource,
        TerrainVertexVector terrainVertexVector,
        WorldSettings worldSettings)
    {
        if (_terrainSets.TryGetValue(terrainVertexVector, out var terrainSet))
        {
            return terrainSet;
        }

        var generatedTerrainSet =
            _terrainGenerator.Generator(appContext, dimensionResource, terrainVertexVector, worldSettings);
        if (generatedTerrainSet == null)
        {
            return null;
        }

        _terrainSets[terrainVertexVector] = generatedTerrainSet;
        return generatedTerrainSet;
    }

    public Chunk? GenerateChunk(DimensionResource dimensionResource, DataRepository dataRepository,
        WorldSettings worldSettings, ChunkVertexVector chunkVertexVector)
    {
        lock (_chunkLock)
        {
            if (_chunks.TryGetValue(chunkVertexVector, out var cachedChunk))
            {
                return cachedChunk;
            }
        }

        // 先获取 chunkVertexVector 对应的 TerrainVertexVector，
        // 再在地形集合中找到该区块范围内的 TerrainTile。
        var terrainVertexVector = chunkVertexVector.ToTerrainVertex();
        var terrainSet = GetTerrainSet(terrainVertexVector);
        if (terrainSet == null)
        {
            return null;
        }

        var chunk = CreateChunk(dimensionResource, chunkVertexVector, terrainSet);
        var biomeRegions = CollectBiomeRegions(chunkVertexVector, terrainSet);
        ApplyBiomeDecorators(chunk, chunkVertexVector, terrainSet, dimensionResource, dataRepository, worldSettings,
            biomeRegions);
        ApplyVoidFallback(chunk, chunkVertexVector, terrainSet, dimensionResource);
        ResolveTileResources(chunk, dataRepository);
        lock (_chunkLock)
        {
            _chunks[chunkVertexVector] = chunk;
        }

        return chunk;
    }

    private static Chunk CreateChunk(DimensionResource dimensionResource, ChunkVertexVector chunkVertexVector,
        TerrainSet terrainSet)
    {
        var chunk = new Chunk();
        for (uint localY = 0; localY < EngineConstant.ChunkEdgeTiles; localY++)
        {
            for (uint localX = 0; localX < EngineConstant.ChunkEdgeTiles; localX++)
            {
                var chunkRelativeVector = new ChunkRelativeVector(localX, localY);
                var terrainRelativeVector = chunkVertexVector.ToTerrainRelative(chunkRelativeVector);
                var terrainTile = terrainSet.GetTerrainTile(terrainRelativeVector);

                foreach (var tileLayerType in Enum.GetValues<TileLayerType>())
                {
                    // Solid cells are filled by biome decorators later.
                    // Solid 格子稍后由生物群系装饰器填充。
                    var tileRef = terrainTile.TerrainType == TerrainType.Solid
                        ? new ResourceRef()
                        : dimensionResource.GetTileRef(terrainTile.TerrainType, tileLayerType);

                    chunk.SetTileStatus(tileLayerType, chunkRelativeVector, new TileStatus
                    {
                        TerrainType = terrainTile.TerrainType,
                        BiomeResource = terrainTile.BiomeResource,
                        TileResourceRef = tileRef
                    });
                }
            }
        }

        return chunk;
    }

    private static Dictionary<string, BiomeRegionData> CollectBiomeRegions(ChunkVertexVector chunkVertexVector,
        TerrainSet terrainSet)
    {
        Dictionary<string, BiomeRegionData> biomeRegions = new();
        for (uint localY = 0; localY < EngineConstant.ChunkEdgeTiles; localY++)
        {
            for (uint localX = 0; localX < EngineConstant.ChunkEdgeTiles; localX++)
            {
                var chunkRelativeVector = new ChunkRelativeVector(localX, localY);
                var terrainRelativeVector = chunkVertexVector.ToTerrainRelative(chunkRelativeVector);
                var terrainTile = terrainSet.GetTerrainTile(terrainRelativeVector);
                if (terrainTile.TerrainType != TerrainType.Solid || terrainTile.BiomeResource == null)
                {
                    continue;
                }

                var biome = terrainTile.BiomeResource;
                var biomeKey = $"{biome.PackId}:{biome.ResourceId}";
                if (!biomeRegions.TryGetValue(biomeKey, out var regionData))
                {
                    regionData = new BiomeRegionData(biome);
                    biomeRegions[biomeKey] = regionData;
                }

                regionData.Cells.Add(chunkRelativeVector);
            }
        }

        return biomeRegions;
    }

    private static void ApplyBiomeDecorators(Chunk chunk, ChunkVertexVector chunkVertexVector, TerrainSet terrainSet,
        DimensionResource dimensionResource, DataRepository dataRepository, WorldSettings worldSettings,
        Dictionary<string, BiomeRegionData> biomeRegions)
    {
        var context = new BiomeDecorationContext(chunk, chunkVertexVector, terrainSet, dimensionResource,
            dataRepository, worldSettings);

        foreach (var regionData in biomeRegions.Values)
        {
            var region = new BiomeDecorationRegion(context, regionData.Biome, regionData.Cells);
            foreach (var decoratorRef in regionData.Biome.Decorators)
            {
                var decoratorResource = dataRepository.Get<BiomeDecoratorResource>(decoratorRef);
                if (decoratorResource == null)
                {
                    continue;
                }

                var decorator = BiomeDecoratorFactory.Create(decoratorResource);
                if (decorator == null)
                {
                    continue;
                }

                foreach (var tileLayerType in Enum.GetValues<TileLayerType>())
                {
                    decorator.Decorate(context, region, tileLayerType);
                }
            }
        }
    }

    private static void ApplyVoidFallback(Chunk chunk, ChunkVertexVector chunkVertexVector, TerrainSet terrainSet,
        DimensionResource dimensionResource)
    {
        // Any Solid cell that no decorator filled falls back to the void tile.
        // 没有被任何装饰器填充的 Solid 格子回退到虚空瓦片。
        for (uint localY = 0; localY < EngineConstant.ChunkEdgeTiles; localY++)
        {
            for (uint localX = 0; localX < EngineConstant.ChunkEdgeTiles; localX++)
            {
                var chunkRelativeVector = new ChunkRelativeVector(localX, localY);
                var terrainRelativeVector = chunkVertexVector.ToTerrainRelative(chunkRelativeVector);
                var terrainTile = terrainSet.GetTerrainTile(terrainRelativeVector);
                if (terrainTile.TerrainType != TerrainType.Solid)
                {
                    continue;
                }

                foreach (var tileLayerType in Enum.GetValues<TileLayerType>())
                {
                    var tileStatus = chunk.GetTileStatus(tileLayerType, chunkRelativeVector);
                    if (!string.IsNullOrEmpty(tileStatus.TileResourceRef.ResourceId))
                    {
                        continue;
                    }

                    tileStatus.TileResourceRef = dimensionResource.GetVoidTileRef(tileLayerType);
                    chunk.SetTileStatus(tileLayerType, chunkRelativeVector, tileStatus);
                }
            }
        }
    }

    /// <summary>
    /// <para>Resolve every unique tile reference once and cache the result in the tile status.</para>
    /// <para>每个唯一的瓦片引用只解析一次，并把结果缓存到瓦片状态中。</para>
    /// </summary>
    /// <param name="chunk"></param>
    /// <param name="dataRepository"></param>
    private static void ResolveTileResources(Chunk chunk, DataRepository dataRepository)
    {
        Dictionary<(string RequesterPackId, string TargetPackId, string ResourceType, string ResourceId), TileResource?>
            tileCache = new();

        foreach (var tileLayerType in Enum.GetValues<TileLayerType>())
        {
            for (var index = 0; index < EngineConstant.ChunkTileCount; index++)
            {
                var tileStatus = chunk.GetTileStatus(tileLayerType, index);
                var reference = tileStatus.TileResourceRef;
                if (string.IsNullOrEmpty(reference.ResourceId))
                {
                    continue;
                }

                var key = (reference.RequesterPackId, reference.TargetPackId, reference.ResourceType,
                    reference.ResourceId);
                if (!tileCache.TryGetValue(key, out var tileResource))
                {
                    tileResource = dataRepository.Get<TileResource>(reference);
                    tileCache[key] = tileResource;
                }

                tileStatus.TileResource = tileResource;
            }
        }
    }

    private sealed class BiomeRegionData(BiomeResource biome)
    {
        public BiomeResource Biome { get; } = biome;

        public List<ChunkRelativeVector> Cells { get; } = [];
    }

    /// <summary>
    /// <para>GetTerrainSet</para>
    /// <para>获取地形集合</para>
    /// </summary>
    /// <param name="terrainVertexVector"></param>
    /// <returns></returns>
    public TerrainSet? GetTerrainSet(TerrainVertexVector terrainVertexVector)
    {
        return _terrainSets.GetValueOrDefault(terrainVertexVector);
    }
}