using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.BiomeDecorators;
using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Core.World.Terrains;
using GlimmerWorks.Shared.Resources;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.World.Chunks;

internal static class ChunkGenerator
{
    /// <summary>
    /// <para>Generate a chunk from terrain</para>
    /// <para>根据地形生成区块</para>
    /// </summary>
    /// <param name="appContext"></param>
    /// <param name="chunkVertexVector"></param>
    /// <param name="loadedDimension"></param>
    /// <returns></returns>
    internal static Chunk Generate(AppContext appContext, ChunkVertexVector chunkVertexVector,
        LoadedDimension loadedDimension)
    {
        var chunk = new Chunk();
        var terrainBlock = loadedDimension.TerrainManager.LoadTerrainBlock(chunkVertexVector.ToTerrainVertex());
        var biomeSectionBlocks = new Dictionary<ResourceRef, BiomeBlock>();
        PopulateChunk(chunk, biomeSectionBlocks, chunkVertexVector, terrainBlock);
        ApplyBiomeDecorators(appContext, biomeSectionBlocks);
        return chunk;
    }

    /// <summary>
    /// <para>Apply biome decorators to all biome section blocks</para>
    /// <para>对所有生物群系块应用生物群系装饰器</para>
    /// </summary>
    /// <param name="appContext"></param>
    /// <param name="biomeSectionBlocks"></param>
    private static void ApplyBiomeDecorators(AppContext appContext,
        Dictionary<ResourceRef, BiomeBlock> biomeSectionBlocks)
    {
        var dataRepository = appContext.DataRepository;
        foreach (var keyValuePair in biomeSectionBlocks)
        {
            var biomeResource = dataRepository.Get<BiomeResource>(keyValuePair.Key);
            if (biomeResource == null)
            {
                continue;
            }

            foreach (var biomeDecoratorRef in biomeResource.BiomeDecoratorList)
            {
                ApplyBiomeDecorator(appContext, biomeDecoratorRef, keyValuePair.Value);
            }
        }
    }

    /// <summary>
    /// <para>Apply a single biome decorator to a biome block</para>
    /// <para>将单个生物群系装饰器应用到生物群系块</para>
    /// </summary>
    /// <param name="appContext"></param>
    /// <param name="biomeDecoratorRef"></param>
    /// <param name="biomeBlock"></param>
    private static void ApplyBiomeDecorator(AppContext appContext, ResourceRef biomeDecoratorRef,
        BiomeBlock biomeBlock)
    {
        var dataRepository = appContext.DataRepository;
        var resourceType = dataRepository.ToResourceType(biomeDecoratorRef.ResourceType);
        if (resourceType == null)
        {
            return;
        }

        var biomeDecorator = appContext.BiomeDecoratorManager.GetBiomeDecorator(resourceType);
        if (biomeDecorator == null)
        {
            return;
        }

        var resource = dataRepository.Get(biomeDecoratorRef);
        if (resource is not BaseBiomeDecoratorResource baseBiomeDecoratorResource)
        {
            return;
        }

        biomeDecorator.Decorator(baseBiomeDecoratorResource,
            biomeBlock.GetCells(baseBiomeDecoratorResource.TileLayerType));
    }

    /// <summary>
    /// <para>Populate all tiles in the chunk</para>
    /// <para>填充区块中的所有瓦片</para>
    /// </summary>
    /// <param name="chunk"></param>
    /// <param name="biomeSectionBlocks"></param>
    /// <param name="chunkVertexVector"></param>
    /// <param name="terrainBlock"></param>
    private static void PopulateChunk(Chunk chunk, Dictionary<ResourceRef, BiomeBlock> biomeSectionBlocks,
        ChunkVertexVector chunkVertexVector, TerrainBlock terrainBlock)
    {
        //Limit the scope to the current chunk.
        //将范围限制在当前区块。
        var tileLayerTypes = Enum.GetValues<TileLayerType>();
        for (var x = 0; x < Constant.ChunkEdgeTiles; x++)
        {
            for (var y = 0; y < Constant.ChunkEdgeTiles; y++)
            {
                var chunkRelativeVector = new ChunkRelativeVector((uint)x, (uint)y);
                var tileVector = new TileVector(chunkVertexVector.X + x, chunkVertexVector.Y + y);
                var terrainRelativeVector = tileVector.ToTerrainRelative();
                foreach (var tileLayerType in tileLayerTypes)
                {
                    PopulateTile(chunk, biomeSectionBlocks, terrainBlock, terrainRelativeVector,
                        chunkRelativeVector, tileLayerType);
                }
            }
        }
    }

    /// <summary>
    /// <para>Populate a single tile layer</para>
    /// <para>填充单个瓦片图层</para>
    /// </summary>
    /// <param name="chunk"></param>
    /// <param name="biomeSectionBlocks"></param>
    /// <param name="terrainBlock"></param>
    /// <param name="terrainRelativeVector"></param>
    /// <param name="chunkRelativeVector"></param>
    /// <param name="tileLayerType"></param>
    private static void PopulateTile(Chunk chunk, Dictionary<ResourceRef, BiomeBlock> biomeSectionBlocks,
        TerrainBlock terrainBlock, TerrainRelativeVector terrainRelativeVector,
        ChunkRelativeVector chunkRelativeVector, TileLayerType tileLayerType)
    {
        var terrainKey = new TerrainKey(terrainRelativeVector, tileLayerType);
        var terrainTile = terrainBlock.GetTerrainTile(terrainKey);
        if (terrainTile == null)
        {
            return;
        }

        if (terrainTile.Value.TerrainType == TerrainType.Biome)
        {
            var biomeResourceRef = terrainTile.Value.ResourceRef;
            if (biomeResourceRef == null)
            {
                return;
            }

            AddBiomeBlockCell(tileLayerType, biomeSectionBlocks, biomeResourceRef,
                new BiomeBlockCell(chunkRelativeVector));
        }
        else
        {
            //Non-living biomes are treated directly as tiles.
            //非生物群系，直接看作瓦片。
            var chunkTileKey = new ChunkTileKey(chunkRelativeVector, tileLayerType);
            chunk.TileStatus[chunkTileKey] = new TileStatus();
        }
    }

    /// <summary>
    /// <para>Add a cell to the biome block of the given resource</para>
    /// <para>将格子添加到指定资源的生物群系块中</para>
    /// </summary>
    /// <param name="tileLayerType"></param>
    /// <param name="biomeSectionBlocks"></param>
    /// <param name="biomeResourceRef"></param>
    /// <param name="biomeBlockCell"></param>
    private static void AddBiomeBlockCell(TileLayerType tileLayerType,
        Dictionary<ResourceRef, BiomeBlock> biomeSectionBlocks,
        ResourceRef biomeResourceRef, BiomeBlockCell biomeBlockCell)
    {
        if (!biomeSectionBlocks.TryGetValue(biomeResourceRef, out var biomeBlock))
        {
            biomeBlock = new BiomeBlock();
            biomeSectionBlocks[biomeResourceRef] = biomeBlock;
        }

        biomeBlock.AddCell(tileLayerType, biomeBlockCell);
    }
}