using GlimmerWorks.Engine.Math;

namespace GlimmerWorks.Engine.World.Generator;

public class Chunk
{
    private readonly Dictionary<TileLayerType, TileStatus[]> _tileStatus = new();

    public Chunk()
    {
        // Create one tile-status array for each declared TileLayerType value.
        // 为每个已声明的 TileLayerType 值创建一个瓦片状态数组。
        foreach (var tileLayerType in Enum.GetValues<TileLayerType>())
        {
            _tileStatus.Add(tileLayerType, new TileStatus[EngineConstant.ChunkTileCount]);
        }
    }

    public TileStatus GetTileStatus(TileLayerType tileLayerType, ChunkRelativeVector chunkRelativeVector)
    {
        return _tileStatus[tileLayerType][chunkRelativeVector.ToChunkTileIndex()];
    }

    public TileStatus GetTileStatus(TileLayerType tileLayerType, int index)
    {
        return _tileStatus[tileLayerType][index];
    }

    public void SetTileStatus(TileLayerType tileLayerType, ChunkRelativeVector chunkRelativeVector, TileStatus tile)
    {
        _tileStatus[tileLayerType][chunkRelativeVector.ToChunkTileIndex()] = tile;
    }

    public void SetTileStatus(TileLayerType tileLayerType, int index, TileStatus tile)
    {
        _tileStatus[tileLayerType][index] = tile;
    }
}
