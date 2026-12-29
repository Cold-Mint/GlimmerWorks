using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.World.Ecs;

namespace GlimmerWorks.Core.World.Terrains;

/// <summary>
/// <para>TerrainGenerator</para>
/// <para>地形生成器</para>
/// </summary>
public static class TerrainGenerator
{
    /// <summary>
    /// <para>TerrainGenerator</para>
    /// <para>生成地形</para>
    /// </summary>
    /// <param name="loadedDimension"></param>
    /// <param name="terrainVertexVector"></param>
    /// <returns></returns>
    public static TerrainBlock Generate(LoadedDimension loadedDimension,
        TerrainVertexVector terrainVertexVector)
    {
        var surfaceHeightArray = new int[Constant.TerrainSetEdgeTiles];
        GetSurfaceHeightArray(surfaceHeightArray, loadedDimension, terrainVertexVector);
        var terrainBlock = new TerrainBlock();
        var terrainKey = new TerrainKey();
        var relativeVector = new TerrainRelativeVector();
        var terrainTile = new TerrainTile();
        var terrainRuleKey = new TerrainRuleKey();
        var tileVector = new TileVector();
        var dimensionBorder = loadedDimension.DimensionBorder;
        var dimensionResource = loadedDimension.DimensionResource;
        var tileLayerTypes = Enum.GetValues<TileLayerType>();
        //sea level height
        //海平面高度
        var seaLevelHeight = (int)MathF.Round(dimensionResource.OceanHeightNormalized *
                                              loadedDimension.DimensionManifest.Height +
                                              loadedDimension.DimensionResource.MinY, MidpointRounding.AwayFromZero);

        foreach (var tileLayerType in tileLayerTypes)
        {
            terrainRuleKey.TileLayerType = tileLayerType;
            terrainKey.TileLayerType = tileLayerType;
            for (var x = 0; x < Constant.TerrainSetEdgeTiles; x++)
            {
                var surfaceHeight = surfaceHeightArray[x];
                tileVector.X = terrainVertexVector.X + x;
                for (var y = 0; y < Constant.TerrainSetEdgeTiles; y++)
                {
                    relativeVector.X = (uint)x;
                    relativeVector.Y = (uint)y;
                    terrainKey.TerrainRelativeVector = relativeVector;
                    tileVector.Y = y + terrainVertexVector.Y + dimensionResource.MinY;
                    var terrainType = GetTerrainType(tileVector, dimensionBorder, surfaceHeight,
                        dimensionResource.MinY, seaLevelHeight);
                    terrainRuleKey.TerrainType = terrainType;
                    terrainTile.TerrainType = terrainType;
                    terrainTile.ResourceRef = dimensionResource.GetTerrainToTile(terrainRuleKey);
                    terrainBlock.SetTerrainTile(terrainKey, terrainTile);
                }
            }
        }

        return terrainBlock;
    }


    /// <summary>
    /// <para>Get terrain type (excluding structures)</para>
    /// <para>获取地形类型（除结构外）</para>
    /// </summary>
    /// <param name="tileVector"></param>
    /// <param name="dimensionBorder"></param>
    /// <param name="surfaceHeight"></param>
    /// <param name="minY"></param>
    /// <param name="seaLevelHeight"></param>
    /// <returns></returns>
    private static TerrainType GetTerrainType(TileVector tileVector, Rect dimensionBorder, int surfaceHeight, int minY,
        int seaLevelHeight)
    {
        if (!dimensionBorder.ContainTileVector(tileVector))
        {
            return TerrainType.Void;
        }

        if (tileVector.Y > surfaceHeight)
        {
            //Greater than ground level.
            //大于地面。
            if (tileVector.Y < seaLevelHeight)
            {
                //Fill liquid at positions above ground level and below sea level.
                //大于地面，小于海面的位置填充液体。
                return TerrainType.Liquid;
            }

            return TerrainType.Air;
        }


        return tileVector.Y == minY ? TerrainType.Bedrock : TerrainType.Biome;
    }

    /// <summary>
    /// <para>GetSurfaceHeightArray</para>
    /// <para>获取表面高度数组</para>
    /// </summary>
    /// <param name="heightArray"></param>
    /// <param name="loadedDimension"></param>
    /// <param name="terrainVertexVector"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    private static void GetSurfaceHeightArray(int[] heightArray, LoadedDimension loadedDimension,
        TerrainVertexVector terrainVertexVector)
    {
        for (var x = 0; x < heightArray.Length; x++)
        {
            heightArray[x] = loadedDimension.DimensionNoiseField.GetSurfaceHeight(x + terrainVertexVector.X);
        }
    }
}