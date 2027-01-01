using GlimmerWorks.Core;
using GlimmerWorks.Core.Archive;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World;
using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Core.World.Terrains;
using GlimmerWorks.Shared.Extensions;
using GlimmerWorks.Shared.Vfs;
using Xunit;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.CoreTests.Units;

/// <summary>
/// <para>Terrain tests</para>
/// <para>地形测试</para>
/// </summary>
public class TerrainTest
{
    /// <summary>
    /// <para>Check whether the bottom row (MinY) of the origin terrain block is bedrock</para>
    /// <para>检查原点地形块的最底部一行（MinY）是否为基岩</para>
    /// </summary>
    [Fact]
    public async Task OriginTerrainBlockBottomRowIsBedrock()
    {
        var loadedDimension = await CreateLoadedDimension();
        var terrainBlock =
            loadedDimension.TerrainManager.LoadTerrainBlock(new TerrainVertexVector(0,
                loadedDimension.DimensionResource.MinY));
        Assert.NotNull(terrainBlock);
        Assert.Equal(Constant.TerrainSetTileCount * Enum.GetValues<TileLayerType>().Length,
            terrainBlock.TerrainTileCount);
        //Check whether the bottom row (MinY) of the terrain block is bedrock.
        //检查地形块的最底部一行（MinY）是否为基岩。
        var terrainKey = new TerrainKey();
        var relativeVector = new TerrainRelativeVector();
        foreach (var tileLayerType in Enum.GetValues<TileLayerType>())
        {
            terrainKey.TileLayerType = tileLayerType;
            relativeVector.Y = 0;
            for (var x = 0; x < Constant.TerrainSetEdgeTiles; x++)
            {
                relativeVector.X = (uint)x;
                terrainKey.TerrainRelativeVector = relativeVector;
                var terrainTile = terrainBlock.GetTerrainTile(terrainKey);
                Assert.NotNull(terrainTile);
                Assert.Equal(TerrainType.Bedrock, terrainTile.Value.TerrainType);
            }
        }
    }

    /// <summary>
    /// <para>Check whether the terrain block beyond the world is void</para>
    /// <para>检查世界之外的地形块是否为虚空</para>
    /// </summary>
    [Fact]
    public async Task BeyondWorldTerrainBlockIsVoid()
    {
        var loadedDimension = await CreateLoadedDimension();
        var beyondTerrainBlock =
            loadedDimension.TerrainManager.LoadTerrainBlock(new TerrainVertexVector(2048, 0));
        Assert.NotNull(beyondTerrainBlock);
        Assert.Equal(Constant.TerrainSetTileCount * Enum.GetValues<TileLayerType>().Length,
            beyondTerrainBlock.TerrainTileCount);
        //Check whether beyond the world is the void.(Regions outside the world boundary must return the void type)
        //检查世界之外是否为虚空。(世界边界之外的区域必须返回void类型)
        var terrainKey = new TerrainKey();
        var relativeVector = new TerrainRelativeVector();
        foreach (var tileLayerType in Enum.GetValues<TileLayerType>())
        {
            terrainKey.TileLayerType = tileLayerType;
            for (var x = 0; x < Constant.TerrainSetEdgeTiles; x++)
            {
                for (var y = 0; y < Constant.TerrainSetEdgeTiles; y++)
                {
                    relativeVector.X = (uint)x;
                    relativeVector.Y = (uint)y;
                    terrainKey.TerrainRelativeVector = relativeVector;
                    var terrainTile = beyondTerrainBlock.GetTerrainTile(terrainKey);
                    Assert.NotNull(terrainTile);
                    Assert.Equal(TerrainType.Void, terrainTile.Value.TerrainType);
                }
            }
        }
    }


    /// <summary>
    /// <para>Check whether inactive terrain blocks are cleared</para>
    /// <para>检查是否清理了不再活跃的地形块</para>
    /// </summary>
    [Fact]
    public async Task TestClearInactiveTerrain()
    {
        var loadedDimension = await CreateLoadedDimension();
        var terrainVertexVector = new TerrainVertexVector();
        var activeTerrainVertexVector = new TerrainVertexVector(Constant.TerrainSetEdgeTiles, 0);
        loadedDimension.TerrainManager.LoadTerrainBlock(terrainVertexVector);
        loadedDimension.TerrainManager.LoadTerrainBlock(activeTerrainVertexVector);
        Assert.True(loadedDimension.TerrainManager.ContainsTerrainBlock(terrainVertexVector));
        Assert.True(loadedDimension.TerrainManager.ContainsTerrainBlock(activeTerrainVertexVector));

        loadedDimension.TerrainManager.BeginTick();
        //Reload one terrain block to mark it as active in the new tick.
        //重新加载一个地形块，将其标记为在新 tick 中活跃。
        loadedDimension.TerrainManager.LoadTerrainBlock(activeTerrainVertexVector);
        loadedDimension.TerrainManager.ClearInactiveTerrain();
        Assert.False(loadedDimension.TerrainManager.ContainsTerrainBlock(terrainVertexVector));
        Assert.True(loadedDimension.TerrainManager.ContainsTerrainBlock(activeTerrainVertexVector));
    }

    /// <summary>
    /// <para>Create a loaded dimension for terrain tests</para>
    /// <para>创建用于地形测试的已加载维度</para>
    /// </summary>
    /// <returns></returns>
    private static async Task<LoadedDimension> CreateLoadedDimension()
    {
        var appContext = new AppContext();
        var count = await appContext.DataPackManager.ScanAndLoad(
            new VirtualPath(appContext.Config.DataPackPath.SplitPath()));
        Assert.True(count > 0);
        var dimensionResource =
            appContext.DataRepository.FirstOrDefaultResources<DimensionResource>(resource =>
                resource.AllowAsStarting);
        Assert.NotNull(dimensionResource);
        var archiveManifest = new ArchiveManifest();
        var archive = appContext.ArchiveManager.CreateArchive(archiveManifest);
        var loadedDimension = archive.CreateDimension(dimensionResource);
        Assert.NotNull(loadedDimension);
        loadedDimension.DimensionManifest.Width = 1024;
        loadedDimension.UpdateDimensionBorder();
        return loadedDimension;
    }
}