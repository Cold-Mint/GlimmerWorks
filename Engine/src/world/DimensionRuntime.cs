using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Decorators;
using GlimmerWorks.Engine.World.Generator;
using GlimmerWorks.Engine.World.Structures;
using GlimmerWorks.Engine.World.Terrain;

namespace GlimmerWorks.Engine.World;

public class DimensionRuntime
{
    private readonly Dictionary<TerrainVertexVector, TerrainSet>
        _terrainSets = new();

    private readonly Dictionary<ChunkVertexVector, Chunk> _chunks = new();
    private readonly Dictionary<ChunkVertexVector, Dictionary<(TileLayerTypes Layer, int Index), TileStatus>>
        _tileEdits = new();
    private readonly Dictionary<(ChunkVertexVector Chunk, TileLayerTypes Layer, int Index), float>
        _miningProgress = new();
    private readonly Lock _chunkLock = new();

    private readonly TerrainGenerator _terrainGenerator = new();

    /// <summary>
    /// <para>Raised after a chunk has been generated and inserted into the runtime.</para>
    /// <para>区块生成并加入运行时后触发。</para>
    /// </summary>
    public event Action<ChunkVertexVector>? ChunkLoaded;

    /// <summary>
    /// <para>Raised before a loaded chunk is removed. Handlers may still read the chunk.</para>
    /// <para>已加载区块被移除前触发。处理器仍可读取该区块。</para>
    /// </summary>
    public event Action<ChunkVertexVector>? ChunkUnloading;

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
            if (!_chunks.ContainsKey(chunkVertexVector))
            {
                return;
            }
        }

        // Let listeners release their per-chunk state while the chunk is still readable.
        // 在区块仍可读取时，让监听者释放其区块状态。
        try
        {
            ChunkUnloading?.Invoke(chunkVertexVector);
        }
        catch (Exception exception)
        {
            LogCat.Error($"[Dimension] chunk unload listener failed for {chunkVertexVector}: {exception}");
        }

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
        WindingCaveCarver.Carve(chunk, chunkVertexVector, terrainSet, dimensionResource,
            dataRepository, worldSettings);
        ApplyStructureTiles(chunk, chunkVertexVector, terrainSet);
        ResolveTileResources(chunk, dataRepository);
        ApplyTileEdits(chunk, chunkVertexVector);
        lock (_chunkLock)
        {
            _chunks[chunkVertexVector] = chunk;
        }

        try
        {
            ChunkLoaded?.Invoke(chunkVertexVector);
        }
        catch (Exception exception)
        {
            LogCat.Error($"[Dimension] chunk load listener failed for {chunkVertexVector}: {exception}");
        }

        return chunk;
    }

    /// <summary>
    /// <para>Apply player edits that were made before this chunk was last unloaded.</para>
    /// <para>重新应用区块上次卸载前玩家所做的修改。</para>
    /// </summary>
    private void ApplyTileEdits(Chunk chunk, ChunkVertexVector chunkVertexVector)
    {
        Dictionary<(TileLayerTypes Layer, int Index), TileStatus>? edits;
        lock (_chunkLock)
        {
            _tileEdits.TryGetValue(chunkVertexVector, out edits);
        }

        if (edits == null)
        {
            return;
        }

        foreach (var ((layer, index), status) in edits)
        {
            chunk.SetTileStatus(layer, index, CloneTileStatus(status));
        }
    }

    /// <summary>
    /// <para>Replace one tile and remember the edit so it survives chunk unloading.</para>
    /// <para>替换一个瓦片并记录修改，使其在区块卸载后仍然保留。</para>
    /// </summary>
    public bool SetTileStatus(ChunkVertexVector chunkVertexVector, TileLayerTypes layer,
        ChunkRelativeVector chunkRelativeVector, TileStatus status)
    {
        var chunk = GetChunk(chunkVertexVector);
        if (chunk == null)
        {
            return false;
        }

        chunk.SetTileStatus(layer, chunkRelativeVector, status);
        var index = chunkRelativeVector.ToChunkTileIndex();
        lock (_chunkLock)
        {
            if (!_tileEdits.TryGetValue(chunkVertexVector, out var edits))
            {
                edits = [];
                _tileEdits[chunkVertexVector] = edits;
            }

            edits[(layer, index)] = CloneTileStatus(status);
            _miningProgress.Remove((chunkVertexVector, layer, index));
        }

        return true;
    }

    /// <summary>
    /// <para>Get the accumulated mining damage to a tile.</para>
    /// <para>获取某个瓦片已经累积的挖掘伤害。</para>
    /// </summary>
    public float GetMiningProgress(ChunkVertexVector chunkVertexVector, TileLayerTypes layer, int index)
    {
        lock (_chunkLock)
        {
            return _miningProgress.GetValueOrDefault((chunkVertexVector, layer, index));
        }
    }

    /// <summary>
    /// <para>Add mining damage to a tile and return the new accumulated value.</para>
    /// <para>给瓦片增加挖掘伤害，并返回新的累计值。</para>
    /// </summary>
    public float AddMiningProgress(ChunkVertexVector chunkVertexVector, TileLayerTypes layer, int index,
        float amount)
    {
        lock (_chunkLock)
        {
            var key = (chunkVertexVector, layer, index);
            var progress = _miningProgress.GetValueOrDefault(key) + System.Math.Max(0.0F, amount);
            _miningProgress[key] = progress;
            return progress;
        }
    }

    /// <summary>
    /// <para>Clear the mining damage to a tile.</para>
    /// <para>清除某个瓦片的挖掘伤害。</para>
    /// </summary>
    public void ClearMiningProgress(ChunkVertexVector chunkVertexVector, TileLayerTypes layer, int index)
    {
        lock (_chunkLock)
        {
            _miningProgress.Remove((chunkVertexVector, layer, index));
        }
    }

    /// <summary>
    /// <para>Get a snapshot of every player tile edit.</para>
    /// <para>获取所有玩家瓦片修改的快照。</para>
    /// </summary>
    public IReadOnlyList<TileEditSnapshot> GetTileEditsSnapshot()
    {
        lock (_chunkLock)
        {
            var result = new List<TileEditSnapshot>();
            foreach (var (chunk, edits) in _tileEdits)
            {
                foreach (var ((layer, index), status) in edits)
                {
                    result.Add(new TileEditSnapshot(chunk, layer, index, CloneTileStatus(status)));
                }
            }

            return result;
        }
    }

    /// <summary>
    /// <para>Restore one player tile edit without requiring the chunk to be loaded.</para>
    /// <para>恢复一个玩家瓦片修改，不要求区块已经加载。</para>
    /// </summary>
    public void RestoreTileEdit(ChunkVertexVector chunkVertexVector, TileLayerTypes layer, int index,
        TileStatus status)
    {
        lock (_chunkLock)
        {
            if (!_tileEdits.TryGetValue(chunkVertexVector, out var edits))
            {
                edits = [];
                _tileEdits[chunkVertexVector] = edits;
            }

            var clone = CloneTileStatus(status);
            edits[(layer, index)] = clone;
            if (_chunks.TryGetValue(chunkVertexVector, out var chunk))
            {
                chunk.SetTileStatus(layer, index, CloneTileStatus(clone));
            }
        }
    }

    /// <summary>
    /// <para>Restore mining progress for one tile.</para>
    /// <para>恢复一个瓦片的挖掘进度。</para>
    /// </summary>
    public void RestoreMiningProgress(ChunkVertexVector chunkVertexVector, TileLayerTypes layer, int index,
        float progress)
    {
        if (progress <= 0.0F)
        {
            return;
        }

        lock (_chunkLock)
        {
            _miningProgress[(chunkVertexVector, layer, index)] = progress;
        }
    }

    /// <summary>
    /// <para>Get a snapshot of every tile that has mining progress.</para>
    /// <para>获取所有存在挖掘进度的瓦片快照。</para>
    /// </summary>
    public IReadOnlyList<(ChunkVertexVector Chunk, TileLayerTypes Layer, int Index, float Progress)>
        GetMiningProgressEntries()
    {
        lock (_chunkLock)
        {
            return _miningProgress
                .Select(static pair => (
                    pair.Key.Chunk,
                    pair.Key.Layer,
                    pair.Key.Index,
                    pair.Value))
                .ToArray();
        }
    }

    private static TileStatus CloneTileStatus(TileStatus status)
    {
        return new TileStatus
        {
            TerrainType = status.TerrainType,
            BiomeResource = status.BiomeResource,
            TileResourceRef = status.TileResourceRef.Clone(),
            TileResource = status.TileResource,
            CollisionMask = status.CollisionMask,
            IsLargeTilePart = status.IsLargeTilePart,
            LargeTileOrigin = status.LargeTileOrigin,
            Rotation = status.Rotation
        };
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

                foreach (var tileLayerType in Enum.GetValues<TileLayerTypes>())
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

                var decorator = BiomeDecoratorFactory.Create(decoratorResource, dataRepository,
                    worldSettings.Seed);
                if (decorator == null)
                {
                    continue;
                }

                foreach (var tileLayerType in Enum.GetValues<TileLayerTypes>())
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

                foreach (var tileLayerType in Enum.GetValues<TileLayerTypes>())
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
    /// <para>Overlay the structure tiles that belong to this chunk.</para>
    /// <para>把属于该区块的结构瓦片覆盖到区块上。</para>
    /// </summary>
    private static void ApplyStructureTiles(Chunk chunk, ChunkVertexVector chunkVertexVector,
        TerrainSet terrainSet)
    {
        var placements = terrainSet.GetStructureTiles(chunkVertexVector);
        if (placements.Count == 0)
        {
            return;
        }

        foreach (var placement in placements)
        {
            var localX = placement.Position.X - chunkVertexVector.X;
            var localY = placement.Position.Y - chunkVertexVector.Y;
            if (localX < 0 || localX >= EngineConstant.ChunkEdgeTiles ||
                localY < 0 || localY >= EngineConstant.ChunkEdgeTiles)
            {
                continue;
            }

            var tileStatus = chunk.GetTileStatus(placement.Layer,
                new ChunkRelativeVector((uint)localX, (uint)localY));
            tileStatus.TileResourceRef = placement.Tile.Clone();
            tileStatus.TerrainType = TerrainType.Structure;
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

        foreach (var tileLayerType in Enum.GetValues<TileLayerTypes>())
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
                tileStatus.CollisionMask = tileResource?.EffectiveCollisionMask ?? TileCollisionMask.None;
            }
        }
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