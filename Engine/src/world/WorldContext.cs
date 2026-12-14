using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Engine.World.Circuits;
using GlimmerWorks.Engine.World.Generator;
using GlimmerWorks.Engine.World.Terrain;

namespace GlimmerWorks.Engine.World;

/// <summary>
/// <para>WorldContext</para>
/// <para>世界上下文</para>
/// </summary>
public class WorldContext : IDisposable
{
    private bool _disposed;

    public WorldContext(WorldSettings worldSettings, AppContext appContext, DimensionResource dimensionResource)
    {
        WorldSettings = worldSettings;
        AppContext = appContext;
        Dimension = dimensionResource;

        DimensionRuntime = new DimensionRuntime();
        EntityManager = new EntityManager();
        CircuitRuntime = new CircuitRuntime();
        CircuitRuntime.Attach(this);
        DimensionRuntime.ChunkLoaded += CircuitRuntime.OnChunkLoaded;
        DimensionRuntime.ChunkUnloading += CircuitRuntime.OnChunkUnloading;
        SystemScheduler = new SystemScheduler();
        SystemScheduler.Attach(this);
    }

    /// <summary>
    /// <para>DimensionRuntime</para>
    /// <para>维度运行时</para>
    /// </summary>
    public DimensionRuntime DimensionRuntime { get; }

    /// <summary>
    /// <para>Dimension-scoped circuit graph and signal solver.</para>
    /// <para>维度级电路图与信号求解器。</para>
    /// </summary>
    public CircuitRuntime CircuitRuntime { get; }

    /// <summary>
    /// <para>WorldSettings</para>
    /// <para>世界设置</para>
    /// </summary>
    public WorldSettings WorldSettings { get; }

    /// <summary>
    /// <para>AppContext</para>
    /// <para>应用上下文。系统可以通过它访问数据仓库和资产包。</para>
    /// </summary>
    public AppContext AppContext { get; }

    /// <summary>
    /// <para>DimensionResource</para>
    /// <para>当前世界所属的维度。</para>
    /// </summary>
    public DimensionResource Dimension { get; }

    /// <summary>
    /// <para>EntityManager</para>
    /// <para>实体管理器</para>
    /// </summary>
    public EntityManager EntityManager { get; }

    /// <summary>
    /// <para>System scheduler</para>
    /// <para>系统调度器</para>
    /// </summary>
    public SystemScheduler SystemScheduler { get; }

    /// <summary>
    /// <para>The leftmost valid tile X. The world is centered on X = 0.</para>
    /// <para>最左侧有效瓦片 X。世界以 X = 0 为中心。</para>
    /// </summary>
    public int WorldMinTileX => -WorldSettings.Width / 2;

    /// <summary>
    /// <para>The rightmost valid tile X.</para>
    /// <para>最右侧有效瓦片 X。</para>
    /// </summary>
    public int WorldMaxTileX => WorldMinTileX + WorldSettings.Width - 1;

    /// <summary>
    /// <para>The leftmost world pixel.</para>
    /// <para>世界最左侧像素坐标。</para>
    /// </summary>
    public float WorldLeftPixels => WorldMinTileX * (float)EngineConstant.TilePixelSize;

    /// <summary>
    /// <para>The rightmost world pixel.</para>
    /// <para>世界最右侧像素坐标。</para>
    /// </summary>
    public float WorldRightPixels => (WorldMaxTileX + 1) * (float)EngineConstant.TilePixelSize;

    /// <summary>
    /// <para>World width in pixels.</para>
    /// <para>世界宽度（像素）。</para>
    /// </summary>
    public float WorldWidthPixels => WorldRightPixels - WorldLeftPixels;

    /// <summary>
    /// <para>World height in pixels.</para>
    /// <para>世界高度（像素）。</para>
    /// </summary>
    public float WorldHeightPixels => WorldSettings.Height * (float)EngineConstant.TilePixelSize;

    /// <summary>
    /// <para>Whether a tile is inside the finite world bounds.</para>
    /// <para>瓦片是否位于有限世界边界内。</para>
    /// </summary>
    public bool IsTileInsideWorld(TileVector tile)
    {
        return tile.X >= WorldMinTileX && tile.X <= WorldMaxTileX &&
               tile.Y >= 0 && tile.Y < WorldSettings.Height;
    }

    /// <summary>
    /// <para>Whether a chunk overlaps the finite world bounds.</para>
    /// <para>区块是否与有限世界边界相交。</para>
    /// </summary>
    public bool IsChunkInsideWorld(ChunkVertexVector chunkVertexVector)
    {
        return chunkVertexVector.X + EngineConstant.ChunkEdgeTiles > WorldMinTileX &&
               chunkVertexVector.X <= WorldMaxTileX &&
               chunkVertexVector.Y + EngineConstant.ChunkEdgeTiles > 0 &&
               chunkVertexVector.Y < WorldSettings.Height;
    }

    /// <summary>
    /// <para>Get a loaded chunk, or <c>null</c> when it has not been generated yet.</para>
    /// <para>获取已加载的区块；尚未生成时返回 <c>null</c>。</para>
    /// </summary>
    public Chunk? GetChunk(ChunkVertexVector chunkVertexVector)
    {
        ThrowIfDisposed();
        return DimensionRuntime.GetChunk(chunkVertexVector);
    }

    /// <summary>
    /// <para>Ensure the terrain set and chunk exist, generating them when needed.</para>
    /// <para>确保地形集合与区块存在，必要时生成。</para>
    /// </summary>
    public Chunk? EnsureChunk(ChunkVertexVector chunkVertexVector)
    {
        ThrowIfDisposed();
        if (!IsChunkInsideWorld(chunkVertexVector))
        {
            return null;
        }

        var terrainVertexVector = chunkVertexVector.ToTerrainVertex();
        DimensionRuntime.GenerateTerrain(AppContext, Dimension, terrainVertexVector, WorldSettings);
        return DimensionRuntime.GenerateChunk(Dimension, AppContext.DataRepository, WorldSettings,
            chunkVertexVector);
    }

    /// <summary>
    /// <para>Get the tile status of a layer from a loaded chunk.</para>
    /// <para>从已加载的区块中读取指定图层的瓦片状态。</para>
    /// </summary>
    public TileStatus? GetTileStatus(TileVector tile, TileLayerTypes tileLayerType)
    {
        ThrowIfDisposed();
        var chunk = DimensionRuntime.GetChunk(tile.ToChunkVertex());
        return chunk?.GetTileStatus(tileLayerType, tile.ToChunkRelative());
    }

    /// <summary>
    /// <para>Get the terrain tile. This generates the owning terrain set when needed.</para>
    /// <para>获取地形格；需要时会生成所属地形集合。</para>
    /// </summary>
    public TerrainTile? GetTerrainTile(TileVector tile)
    {
        ThrowIfDisposed();
        if (!IsTileInsideWorld(tile))
        {
            return null;
        }

        var terrainVertexVector = tile.ToTerrainVertex();
        var terrainSet = DimensionRuntime.GenerateTerrain(AppContext, Dimension, terrainVertexVector, WorldSettings);
        return terrainSet?.GetTerrainTile(tile.ToTerrainRelative());
    }

    /// <summary>
    /// <para>Get the per-side collision mask of a tile layer.</para>
    /// <para>获取某个瓦片图层的逐面碰撞掩码。</para>
    /// </summary>
    public TileCollisionMask GetTileCollisionMask(TileVector tile, TileLayerTypes layer = TileLayerTypes.Ground)
    {
        ThrowIfDisposed();
        if (!IsTileInsideWorld(tile))
        {
            // The world boundary behaves like a solid wall so the player cannot
            // leave the finite world even if another system forgets to clamp.
            // 世界边界按实心墙处理，即使其他系统忘记钳制，玩家也无法离开有限世界。
            return TileCollisionMask.All;
        }

        var chunk = DimensionRuntime.GetChunk(tile.ToChunkVertex());
        if (chunk != null)
        {
            var status = chunk.GetTileStatus(layer, tile.ToChunkRelative());
            return status.CollisionMask.Rotate(status.Rotation);
        }

        // Before a chunk is loaded only the terrain type is known, so use the
        // historical all-sides approximation for non-air ground cells.
        // 区块尚未加载时只能获得地形类型，因此非空气地面仍按四面阻挡近似。
        if (layer != TileLayerTypes.Ground)
        {
            return TileCollisionMask.None;
        }

        var terrainTile = GetTerrainTile(tile);
        return terrainTile is { TerrainType: not TerrainType.Air }
            ? TileCollisionMask.All
            : TileCollisionMask.None;
    }

    /// <summary>
    /// <para>Get the collision box of a tile, or <c>null</c> when it has no collision.</para>
    /// <para>获取瓦片的碰撞盒；没有碰撞时返回 <c>null</c>。</para>
    /// </summary>
    public TileCollisionBox? GetTileCollisionBox(TileVector tile, TileLayerTypes layer = TileLayerTypes.Ground)
    {
        ThrowIfDisposed();
        var mask = GetTileCollisionMask(tile, layer);
        if (mask == TileCollisionMask.None)
        {
            return null;
        }

        TileResource? tileResource = null;
        TileStatus? tileStatus = null;
        var origin = tile;
        var chunk = DimensionRuntime.GetChunk(tile.ToChunkVertex());
        if (chunk != null)
        {
            var status = chunk.GetTileStatus(layer, tile.ToChunkRelative());
            tileStatus = status;
            tileResource = status.TileResource;
            if (status.IsLargeTilePart)
            {
                origin = status.LargeTileOrigin;
            }
        }

        var canonicalWidth = System.Math.Max(1, tileResource?.Width ?? 1);
        var canonicalHeight = System.Math.Max(1, tileResource?.Height ?? 1);
        var offsetX = tileResource?.CollisionOffset.X ?? 0.0F;
        var offsetY = tileResource?.CollisionOffset.Y ?? 0.0F;
        var width = tileResource?.CollisionWidth ?? 1.0F;
        var height = tileResource?.CollisionHeight ?? 1.0F;
        var rotation = tileStatus?.Rotation ?? TileRotation.Deg0;
        var rotatedOffsetX = offsetX;
        var rotatedOffsetY = offsetY;
        var rotatedWidth = width;
        var rotatedHeight = height;
        switch (rotation)
        {
            case TileRotation.Deg90:
                rotatedOffsetX = offsetY;
                rotatedOffsetY = canonicalWidth - offsetX - width;
                rotatedWidth = height;
                rotatedHeight = width;
                break;
            case TileRotation.Deg180:
                rotatedOffsetX = canonicalWidth - offsetX - width;
                rotatedOffsetY = canonicalHeight - offsetY - height;
                break;
            case TileRotation.Deg270:
                rotatedOffsetX = canonicalHeight - offsetY - height;
                rotatedOffsetY = offsetX;
                rotatedWidth = height;
                rotatedHeight = width;
                break;
        }

        if (rotatedWidth <= 0.0F || rotatedHeight <= 0.0F)
        {
            return null;
        }

        var left = (origin.X + rotatedOffsetX) * EngineConstant.TilePixelSize;
        var bottom = (origin.Y + rotatedOffsetY) * EngineConstant.TilePixelSize;
        return new TileCollisionBox(
            left,
            bottom,
            left + rotatedWidth * EngineConstant.TilePixelSize,
            bottom + rotatedHeight * EngineConstant.TilePixelSize,
            mask);
    }

    /// <summary>
    /// <para>Whether the ground layer of a tile has any collision.</para>
    /// <para>瓦片的地面层是否有任意方向碰撞。</para>
    /// </summary>
    public bool IsSolidTile(TileVector tile)
    {
        return GetTileCollisionBox(tile) is not null;
    }

    /// <summary>
    /// <para>Whether the player can stand on top of the tile.</para>
    /// <para>玩家是否可以站在该瓦片上方。</para>
    /// </summary>
    public bool CanStandOnTile(TileVector tile)
    {
        return GetTileCollisionBox(tile) is { } box &&
               (box.Mask & TileCollisionMask.Top) != 0;
    }

    /// <summary>
    /// <para>Whether a tile layer currently contains no tile.</para>
    /// <para>指定瓦片图层当前是否为空。</para>
    /// </summary>
    public bool IsTileLayerEmpty(TileVector tile, TileLayerTypes layer)
    {
        ThrowIfDisposed();
        if (!IsTileInsideWorld(tile))
        {
            return false;
        }

        var chunk = DimensionRuntime.GetChunk(tile.ToChunkVertex());
        if (chunk == null)
        {
            if (layer != TileLayerTypes.Ground)
            {
                return true;
            }

            var terrainTile = GetTerrainTile(tile);
            return terrainTile is not { TerrainType: not TerrainType.Air };
        }

        var status = chunk.GetTileStatus(layer, tile.ToChunkRelative());
        if (layer == TileLayerTypes.Ground)
        {
            return status.TerrainType == TerrainType.Air;
        }

        if (string.IsNullOrEmpty(status.TileResourceRef.ResourceId))
        {
            return true;
        }

        var airReference = Dimension.GetTileRef(TerrainType.Air, layer);
        return status.TileResourceRef.ResourceId == airReference.ResourceId &&
               (string.IsNullOrEmpty(airReference.TargetPackId) ||
                status.TileResourceRef.TargetPackId == airReference.TargetPackId);
    }

    /// <summary>
    /// <para>Get the accumulated mining damage of a tile layer.</para>
    /// <para>获取指定瓦片图层已经累积的挖掘伤害。</para>
    /// </summary>
    public float GetMiningProgress(TileVector tile, TileLayerTypes layer)
    {
        ThrowIfDisposed();
        var local = tile.ToChunkRelative();
        return DimensionRuntime.GetMiningProgress(tile.ToChunkVertex(), layer, local.ToChunkTileIndex());
    }

    /// <summary>
    /// <para>Get a snapshot of every tile that currently has mining progress.</para>
    /// <para>获取当前所有存在挖掘进度的瓦片快照。</para>
    /// </summary>
    public IReadOnlyList<MiningProgressEntry> GetMiningProgressEntries()
    {
        ThrowIfDisposed();
        var rawEntries = DimensionRuntime.GetMiningProgressEntries();
        var result = new List<MiningProgressEntry>(rawEntries.Count);
        foreach (var (chunk, layer, index, progress) in rawEntries)
        {
            var local = new ChunkRelativeVector(
                (uint)(index % EngineConstant.ChunkEdgeTiles),
                (uint)(index / EngineConstant.ChunkEdgeTiles));
            result.Add(new MiningProgressEntry(chunk.ToTile(local), layer, progress));
        }

        return result;
    }

    /// <summary>
    /// <para>Add mining damage to a tile layer and return the accumulated value.</para>
    /// <para>给指定瓦片图层增加挖掘伤害，并返回累计值。</para>
    /// </summary>
    public float AddMiningProgress(TileVector tile, TileLayerTypes layer, float amount)
    {
        ThrowIfDisposed();
        var local = tile.ToChunkRelative();
        return DimensionRuntime.AddMiningProgress(tile.ToChunkVertex(), layer, local.ToChunkTileIndex(), amount);
    }

    /// <summary>
    /// <para>Clear the accumulated mining damage of a tile layer.</para>
    /// <para>清除指定瓦片图层的挖掘进度。</para>
    /// </summary>
    public void ClearMiningProgress(TileVector tile, TileLayerTypes layer)
    {
        ThrowIfDisposed();
        var local = tile.ToChunkRelative();
        DimensionRuntime.ClearMiningProgress(tile.ToChunkVertex(), layer, local.ToChunkTileIndex());
    }

    /// <summary>
    /// <para>
    /// Rotate the first placed tile under the given position clockwise to the next
    /// orientation allowed by its tile resource.
    /// </para>
    /// <para>
    /// 把指定位置下第一个已放置瓦片顺时针旋转到资源允许的下一个方向。
    /// </para>
    /// </summary>
    public bool TryRotateTileAt(TileVector tile, bool includeSignalLayer = true,
        bool includeCircuitLayer = true)
    {
        ThrowIfDisposed();

        var layerOrder = new List<TileLayerTypes>(5);
        if (includeSignalLayer)
        {
            layerOrder.Add(TileLayerTypes.Signal);
        }

        if (includeCircuitLayer)
        {
            layerOrder.Add(TileLayerTypes.Circuit);
        }

        layerOrder.Add(TileLayerTypes.Ground);
        layerOrder.Add(TileLayerTypes.BackgroundDecoration);
        layerOrder.Add(TileLayerTypes.BackGroud);

        foreach (var layer in layerOrder)
        {
            if (IsTileLayerEmpty(tile, layer))
            {
                continue;
            }

            var status = GetTileStatus(tile, layer);
            if (status?.TileResource is not { } tileResource ||
                string.IsNullOrEmpty(status.TileResourceRef.ResourceId))
            {
                continue;
            }

            if (!tileResource.Rotatable)
            {
                return false;
            }

            var origin = status.IsLargeTilePart ? status.LargeTileOrigin : tile;
            var originStatus = GetTileStatus(origin, layer);
            if (originStatus == null)
            {
                return false;
            }

            var next = originStatus.Rotation.NextAllowed(tileResource.EffectiveRotationMask);
            if (next == originStatus.Rotation)
            {
                return false;
            }

            var canonicalWidth = System.Math.Max(1, tileResource.Width);
            var canonicalHeight = System.Math.Max(1, tileResource.Height);
            var (oldWidth, oldHeight) = TileRotationExtensions.RotatedSize(
                canonicalWidth, canonicalHeight, originStatus.Rotation);
            var (newWidth, newHeight) = TileRotationExtensions.RotatedSize(
                canonicalWidth, canonicalHeight, next);

            bool IsPartOfOldTile(TileVector cell)
            {
                if (cell == origin)
                {
                    return true;
                }

                var cellStatus = GetTileStatus(cell, layer);
                return cellStatus is { IsLargeTilePart: true } &&
                       cellStatus.LargeTileOrigin == origin;
            }

            // Refuse the rotation when the new footprint would overlap another tile.
            // 新占位与其它瓦片重叠时拒绝旋转。
            for (var y = 0; y < newHeight; y++)
            {
                for (var x = 0; x < newWidth; x++)
                {
                    var cell = new TileVector(origin.X + x, origin.Y + y);
                    if (!IsTileInsideWorld(cell))
                    {
                        return false;
                    }

                    var cellStatus = GetTileStatus(cell, layer);
                    if (cellStatus == null ||
                        (!IsTileLayerEmpty(cell, layer) && !IsPartOfOldTile(cell)))
                    {
                        return false;
                    }
                }
            }

            var airReference = Dimension.GetTileRef(TerrainType.Air, layer);
            for (var y = 0; y < oldHeight; y++)
            {
                for (var x = 0; x < oldWidth; x++)
                {
                    var cell = new TileVector(origin.X + x, origin.Y + y);
                    if (x < newWidth && y < newHeight)
                    {
                        continue;
                    }

                    SetTile(cell, layer, airReference, TerrainType.Air);
                }
            }

            for (var y = 0; y < newHeight; y++)
            {
                for (var x = 0; x < newWidth; x++)
                {
                    var cell = new TileVector(origin.X + x, origin.Y + y);
                    SetTile(cell, layer, originStatus.TileResourceRef, originStatus.TerrainType,
                        origin, next);
                }
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// <para>Replace one tile layer with a new tile status.</para>
    /// <para>用新的瓦片状态替换指定图层。</para>
    /// </summary>
    public bool SetTile(TileVector tile, TileLayerTypes layer, ResourceRef tileReference, TerrainType terrainType,
        TileVector? largeTileOrigin = null, TileRotation rotation = TileRotation.Deg0)
    {
        ThrowIfDisposed();
        if (!IsTileInsideWorld(tile))
        {
            return false;
        }

        var chunkVertex = tile.ToChunkVertex();
        var chunk = DimensionRuntime.GetChunk(chunkVertex) ?? EnsureChunk(chunkVertex);
        if (chunk == null)
        {
            return false;
        }

        var tileResource = tileReference.IsValid
            ? AppContext.DataRepository.Get<TileResource>(tileReference)
            : null;
        var chunkRelative = tile.ToChunkRelative();
        var current = chunk.GetTileStatus(layer, chunkRelative);
        var placed = DimensionRuntime.SetTileStatus(chunkVertex, layer, chunkRelative, new TileStatus
        {
            TerrainType = terrainType,
            BiomeResource = current.BiomeResource,
            TileResourceRef = tileReference.Clone(),
            TileResource = tileResource,
            CollisionMask = tileResource?.EffectiveCollisionMask ?? TileCollisionMask.None,
            IsLargeTilePart = largeTileOrigin.HasValue,
            LargeTileOrigin = largeTileOrigin ?? default,
            Rotation = rotation
        });

        if (placed)
        {
            CircuitRuntime.NotifyTileChanged(tile, layer);
        }

        return placed;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        DimensionRuntime.ChunkLoaded -= CircuitRuntime.OnChunkLoaded;
        DimensionRuntime.ChunkUnloading -= CircuitRuntime.OnChunkUnloading;
        CircuitRuntime.Detach();
        SystemScheduler.DetachAll();
        EntityManager.Dispose();
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
