using GlimmerWorks.Core;
using GlimmerWorks.Core.Math;
using Xunit;

namespace GlimmerWorks.CoreTests.Units;

public class CoordinateConverterTest
{
    /// <summary>
    /// <para>TestCoveredChunks</para>
    /// <para>测试覆盖的区块</para>
    /// </summary>
    [Fact]
    public void TestCoveredChunks()
    {
        AssertCovered<ChunkVertexVector>(CoordinateConverter.CoveredChunks, [], new Rect
        {
            X = 0,
            Y = 0,
            H = 0,
            W = 0
        });
        AssertCovered<ChunkVertexVector>(CoordinateConverter.CoveredChunks, [], new Rect
        {
            X = -5,
            Y = -5,
            H = -5,
            W = -5
        });
        AssertCovered(CoordinateConverter.CoveredChunks,
            [new ChunkVertexVector(-Constant.ChunkEdgeTiles, -Constant.ChunkEdgeTiles)],
            new Rect
            {
                X = -5,
                Y = -5,
                H = 5,
                W = 5
            });
        AssertCovered(CoordinateConverter.CoveredChunks,
            [new ChunkVertexVector(-Constant.ChunkEdgeTiles * 2, -Constant.ChunkEdgeTiles)],
            new Rect
            {
                X = -5 - Constant.ChunkEdgeTiles,
                Y = -5,
                H = 5,
                W = 5
            });
        AssertCovered(CoordinateConverter.CoveredChunks,
            [
                new ChunkVertexVector(-Constant.ChunkEdgeTiles, -Constant.ChunkEdgeTiles),
                new ChunkVertexVector(-Constant.ChunkEdgeTiles, 0),
                new ChunkVertexVector(0, -Constant.ChunkEdgeTiles),
                new ChunkVertexVector(0, 0)
            ],
            new Rect
            {
                X = -2,
                Y = -2,
                H = 5,
                W = 5
            });
        //Here it is asserted that the collection has been cleared inside the method!
        //在这里断言，方法内清空了集合！（预期方法内不应该清空）
        AssertCovered(CoordinateConverter.CoveredChunks,
            [
                new ChunkVertexVector(-Constant.ChunkEdgeTiles, -Constant.ChunkEdgeTiles),
                new ChunkVertexVector(0, 0)
            ],
            new Rect
            {
                X = -5,
                Y = -5,
                H = 5,
                W = 5
            },
            new Rect
            {
                X = 0,
                Y = 0,
                H = 5,
                W = 5
            });
    }

    /// <summary>
    /// <para>TestCoveredTerrains</para>
    /// <para>测试覆盖的地形集合</para>
    /// </summary>
    [Fact]
    public void TestCoveredTerrains()
    {
        AssertCovered<TerrainVertexVector>(CoordinateConverter.CoveredTerrains, [], new Rect
        {
            X = 0,
            Y = 0,
            H = 0,
            W = 0
        });
        AssertCovered<TerrainVertexVector>(CoordinateConverter.CoveredTerrains, [], new Rect
        {
            X = -5,
            Y = -5,
            H = -5,
            W = -5
        });
        AssertCovered(CoordinateConverter.CoveredTerrains,
            [new TerrainVertexVector(-Constant.TerrainSetEdgeTiles, -Constant.TerrainSetEdgeTiles)],
            new Rect
            {
                X = -5,
                Y = -5,
                H = 5,
                W = 5
            });
        AssertCovered(CoordinateConverter.CoveredTerrains,
            [new TerrainVertexVector(-Constant.TerrainSetEdgeTiles * 2, -Constant.TerrainSetEdgeTiles)],
            new Rect
            {
                X = -5 - Constant.TerrainSetEdgeTiles,
                Y = -5,
                H = 5,
                W = 5
            });
        AssertCovered(CoordinateConverter.CoveredTerrains,
            [
                new TerrainVertexVector(-Constant.TerrainSetEdgeTiles, -Constant.TerrainSetEdgeTiles),
                new TerrainVertexVector(-Constant.TerrainSetEdgeTiles, 0),
                new TerrainVertexVector(0, -Constant.TerrainSetEdgeTiles),
                new TerrainVertexVector(0, 0)
            ],
            new Rect
            {
                X = -2,
                Y = -2,
                H = 5,
                W = 5
            });
        // CoveredTerrains should not clear the caller's set.
        // 验证 CoveredTerrains 不应清空调用者传入的集合。
        AssertCovered(CoordinateConverter.CoveredTerrains,
            [
                new TerrainVertexVector(-Constant.TerrainSetEdgeTiles, -Constant.TerrainSetEdgeTiles),
                new TerrainVertexVector(0, 0)
            ],
            new Rect
            {
                X = -5,
                Y = -5,
                H = 5,
                W = 5
            },
            new Rect
            {
                X = 0,
                Y = 0,
                H = 5,
                W = 5
            });
    }

    /// <summary>
    /// <para>Assert the vertices covered by the given rectangles</para>
    /// <para>断言给定矩形覆盖的顶点集合</para>
    /// </summary>
    /// <param name="cover"></param>
    /// <param name="expected"></param>
    /// <param name="rects"></param>
    /// <typeparam name="T"></typeparam>
    private static void AssertCovered<T>(
        Action<Rect, HashSet<T>> cover,
        T[] expected,
        params Rect[] rects)
    {
        HashSet<T> result = [];
        foreach (var rect in rects)
        {
            cover(rect, result);
        }

        if (expected.Length == 0)
        {
            Assert.Empty(result);
            return;
        }

        Assert.Equal(expected, result);
    }
}
