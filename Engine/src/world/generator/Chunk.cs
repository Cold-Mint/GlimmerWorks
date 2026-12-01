using GlimmerWorks.Engine.Math;

namespace GlimmerWorks.Engine.World.Generator;

public class Chunk
{
    private readonly TileStatus[] _tileStatus = new TileStatus[EngineConstant.ChunkTileCount];

    public TileStatus GetTileStatus(ChunkRelativeVector chunkRelativeVector)
    {
        return _tileStatus[chunkRelativeVector.ToChunkTileIndex()];
    }

    public TileStatus GetTileStatus(int index)
    {
        return _tileStatus[index];
    }

    public void SetTileStatus(ChunkRelativeVector chunkRelativeVector, TileStatus tile)
    {
        _tileStatus[chunkRelativeVector.ToChunkTileIndex()] = tile;
    }

    public void SetTileStatus(int index, TileStatus tile)
    {
        _tileStatus[index] = tile;
    }
}
