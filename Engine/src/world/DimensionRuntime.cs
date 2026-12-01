using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.generator;
using GlimmerWorks.Engine.World.Generator;
using GlimmerWorks.Engine.World.Terrain;

namespace GlimmerWorks.Engine.World;

public class DimensionRuntime
{
    private readonly Dictionary<TerrainVertexVector, TerrainSet>
        _terrainSets = new();


    private readonly TerrainGenerator _terrainGenerator = new();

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

    public Chunk? GenerateChunk(ChunkVertexVector chunkVertexVector)
    {
        // 先获取 chunkVertexVector 对应的 TerrainVertexVector，
        // 再在地形集合中找到该区块范围内的 TerrainTile。
        var terrainVertexVector = chunkVertexVector.ToTerrainVertex();
        var terrainSet = GetTerrainSet(terrainVertexVector);
        if (terrainSet == null)
        {
            return null;
        }

        var chunk = new Chunk();
        for (uint localY = 0; localY < EngineConstant.ChunkEdgeTiles; localY++)
        {
            for (uint localX = 0; localX < EngineConstant.ChunkEdgeTiles; localX++)
            {
                var chunkRelativeVector = new ChunkRelativeVector(localX, localY);
                var terrainRelativeVector = chunkVertexVector.ToTerrainRelative(chunkRelativeVector);
                var terrainTile = terrainSet.GetTerrainTile(terrainRelativeVector);
                chunk.SetTileStatus(chunkRelativeVector, new TileStatus
                {
                    TerrainType = terrainTile.TerrainType,
                    BiomeResource = terrainTile.BiomeResource
                });
            }
        }

        return chunk;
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