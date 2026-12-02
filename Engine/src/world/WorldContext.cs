using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Ecs;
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
        SystemScheduler = new SystemScheduler();
        SystemScheduler.Attach(this);
    }

    /// <summary>
    /// <para>DimensionRuntime</para>
    /// <para>维度运行时</para>
    /// </summary>
    public DimensionRuntime DimensionRuntime { get; }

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
    public TileStatus? GetTileStatus(TileVector tile, TileLayerType tileLayerType)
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
    /// <para>Whether the ground layer of a tile blocks movement.</para>
    /// <para>瓦片的地面层是否阻挡移动。</para>
    /// </summary>
    public bool IsSolidTile(TileVector tile)
    {
        ThrowIfDisposed();
        if (!IsTileInsideWorld(tile))
        {
            // The world boundary behaves like a solid wall so the player cannot
            // leave the finite world even if another system forgets to clamp.
            // 世界边界按实心墙处理，即使其他系统忘记钳制，玩家也无法离开有限世界。
            return true;
        }

        var chunk = DimensionRuntime.GetChunk(tile.ToChunkVertex());
        if (chunk != null)
        {
            return chunk.GetTileStatus(TileLayerType.Ground, tile.ToChunkRelative()).TerrainType !=
                   TerrainType.Air;
        }

        var terrainTile = GetTerrainTile(tile);
        if (terrainTile is not { } tileValue)
        {
            return false;
        }

        return tileValue.TerrainType != TerrainType.Air;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SystemScheduler.DetachAll();
        EntityManager.Dispose();
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
