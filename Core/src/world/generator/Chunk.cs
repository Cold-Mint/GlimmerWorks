using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.World.Tile;

namespace GlimmerWorks.Core.World.Generator;

public class Chunk
{
    private readonly Dictionary<TileLayerTypes, TileStatus[]> _tileStatus = new();

    /// <summary>
    /// <para>
    /// Incremented whenever a tile status changes. Caches derived from chunk data
    /// (for example the lighting cell cache) can compare this value.
    /// </para>
    /// <para>
    /// 每当瓦片状态变化时递增。由区块数据派生的缓存（例如光照格子缓存）可以比较该值。
    /// </para>
    /// </summary>
    public long Version { get; private set; }

    public Chunk()
    {
        // Create one tile-status array for each declared TileLayerTypes value.
        // 为每个已声明的 TileLayerTypes 值创建一个瓦片状态数组。
        foreach (var tileLayerType in Enum.GetValues<TileLayerTypes>())
        {
            _tileStatus.Add(tileLayerType, new TileStatus[EngineConstant.ChunkTileCount]);
        }
    }

    public TileStatus GetTileStatus(TileLayerTypes tileLayerType, ChunkRelativeVector chunkRelativeVector)
    {
        return _tileStatus[tileLayerType][chunkRelativeVector.ToChunkTileIndex()];
    }

    public TileStatus GetTileStatus(TileLayerTypes tileLayerType, int index)
    {
        return _tileStatus[tileLayerType][index];
    }

    /// <summary>
    /// <para>
    /// Get the flat tile-status span of one layer. Callers that read many cells
    /// (for example the lighting grid) can cache the span and avoid a dictionary
    /// lookup per cell.
    /// </para>
    /// <para>
    /// 获取一个图层的扁平瓦片状态跨度。需要连续读取大量格子（例如光照网格）的调用方
    /// 可以缓存该跨度，避免逐格字典查找。
    /// </para>
    /// </summary>
    public ReadOnlySpan<TileStatus> GetTileStatusSpan(TileLayerTypes tileLayerType)
    {
        return _tileStatus[tileLayerType];
    }

    public void SetTileStatus(TileLayerTypes tileLayerType, ChunkRelativeVector chunkRelativeVector, TileStatus tile)
    {
        _tileStatus[tileLayerType][chunkRelativeVector.ToChunkTileIndex()] = tile;
        Version++;
    }

    public void SetTileStatus(TileLayerTypes tileLayerType, int index, TileStatus tile)
    {
        _tileStatus[tileLayerType][index] = tile;
        Version++;
    }
}
