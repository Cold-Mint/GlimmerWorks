using GlimmerWorks.Core;
using GlimmerWorks.Core.Math;
using Xunit;

namespace GlimmerWorks.CoreTests.Math;

public class CoordinateConverterTests
{
    /// <summary>
    /// <para>Verifies that converting a tile to chunk coordinates rounds down for negative coordinates.</para>
    /// <para>验证将瓦片坐标转换为区块坐标时，负坐标向下取整。</para>
    /// </summary>
    [Fact]
    public void TileToChunk_RoundsDownForNegativeCoordinates()
    {
        var tile = new TileVector(-1, 16);

        Assert.Equal(new ChunkVertexVector(-16, 16), tile.ToChunkVertex());
        Assert.Equal(new ChunkRelativeVector(15, 0), tile.ToChunkRelative());
    }

    /// <summary>
    /// <para>Verifies that tile coordinates and chunk-local indices convert back and forth consistently.</para>
    /// <para>验证瓦片坐标与区块内局部索引之间往返转换一致。</para>
    /// </summary>
    [Fact]
    public void TileIndex_RoundTripsThroughCoordinates()
    {
        var tile = new TileVector(35, 50);

        var chunk = tile.ToChunkVertex();
        var local = tile.ToChunkRelative();
        var index = tile.ToChunkTileIndex();

        Assert.Equal(tile, chunk.ToTile(local));
        Assert.Equal(local, CoordinateConverter.FromChunkTileIndex(index));
    }

    /// <summary>
    /// <para>Verifies that out-of-range chunk tile indices are rejected.</para>
    /// <para>验证越界的区块瓦片索引会被拒绝。</para>
    /// </summary>
    /// <param name="index">The out-of-range tile index. 越界的瓦片索引。</param>
    [Theory]
    [InlineData(-1)]
    [InlineData(EngineConstant.ChunkTileCount)]
    public void FromChunkTileIndex_RejectsOutOfRangeValues(int index)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CoordinateConverter.FromChunkTileIndex(index));
    }

    /// <summary>
    /// <para>Verifies that converting world pixel coordinates to tile coordinates uses floor division.</para>
    /// <para>验证将世界像素坐标转换为瓦片坐标时使用向下取整除法。</para>
    /// </summary>
    [Fact]
    public void WorldToTile_UsesFloorDivision()
    {
        Assert.Equal(new TileVector(0, 0), CoordinateConverter.WorldToTile(new System.Numerics.Vector2(0, 0)));
        Assert.Equal(new TileVector(-1, -1), CoordinateConverter.WorldToTile(new System.Numerics.Vector2(-1, -1)));
        Assert.Equal(new TileVector(2, 3), CoordinateConverter.WorldToTile(new System.Numerics.Vector2(32, 48)));
    }
}
