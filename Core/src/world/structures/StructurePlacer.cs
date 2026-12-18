using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Terrain;
using GlimmerWorks.Core.World.Runtime;
using GlimmerWorks.Core.World.Tile;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Structures;

/// <summary>
/// <para>Places the structures declared by a dimension into a terrain set.</para>
/// <para>把维度声明的结构放置到地形集合中。</para>
/// </summary>
/// <remarks>
/// <para>
/// Structures are placed after terrain generation. Every condition contributes a mask; their
/// intersection is the set of valid origins. Structures are committed as a whole or discarded
/// as a whole, and structures must fit completely inside the current terrain set.
/// </para>
/// <para>
/// 结构在地形生成后放置。每个条件产生一个掩码，所有掩码的交集就是有效原点集合。
/// 结构要么整体放置，要么整体丢弃；结构必须完整位于当前地形集合内。
/// </para>
/// </remarks>
public sealed class StructurePlacer
{
    private readonly StructureGeneratorRegistry _generators;
    private readonly StructureConditionRegistry _conditions;

    public StructurePlacer(StructureGeneratorRegistry? generators = null,
        StructureConditionRegistry? conditions = null)
    {
        _generators = generators ?? new StructureGeneratorRegistry();
        _conditions = conditions ?? new StructureConditionRegistry();
    }

    /// <summary>
    /// <para>Generate and place the structures of one terrain set.</para>
    /// <para>生成并放置一个地形集合中的结构。</para>
    /// </summary>
    public void PlaceStructures(AppContext appContext, DimensionResource dimension, TerrainSet terrainSet,
        TerrainVertexVector terrainVertexVector, WorldSettings worldSettings)
    {
        if (dimension.Structures.Count == 0)
        {
            return;
        }

        var definitions = new List<(StructureResource Structure, int Index)>();
        for (var index = 0; index < dimension.Structures.Count; index++)
        {
            var structure = appContext.DataRepository.Get<StructureResource>(dimension.Structures[index]);
            if (structure != null)
            {
                definitions.Add((structure, index));
            }
        }

        if (definitions.Count == 0)
        {
            return;
        }

        var context = new StructureGenerationContext(terrainSet, terrainVertexVector, dimension, worldSettings);
        var occupied = new bool[EngineConstant.TerrainSetTileCount];
        Array.Fill(occupied, true);
        var conditionMask = new bool[EngineConstant.TerrainSetTileCount];
        var structureMask = new bool[EngineConstant.TerrainSetTileCount];

        var ordered = definitions
            .OrderByDescending(static pair => pair.Structure.Priority)
            .ThenBy(static pair => pair.Index);

        foreach (var (definition, _) in ordered)
        {
            // An empty condition list means the structure is never placed.
            // 条件列表为空表示永远不会放置。
            if (definition.Conditions.Count == 0)
            {
                continue;
            }

            var generator = _generators.Find(definition.StructureType);
            if (generator == null)
            {
                LogCat.Warn(
                    $"Unknown structure generator type: {definition.StructureType} " +
                    $"({definition.PackId}:{definition.ResourceId}).");
                continue;
            }

            Array.Fill(structureMask, true);
            var valid = true;
            foreach (var conditionRef in definition.Conditions)
            {
                var condition = appContext.DataRepository.Get<StructureConditionResource>(conditionRef);
                if (condition == null)
                {
                    valid = false;
                    break;
                }

                var processor = _conditions.Find(condition.Processor);
                if (processor == null)
                {
                    valid = false;
                    break;
                }

                Array.Fill(conditionMask, false);
                processor.FillMask(context, condition, conditionMask);
                for (var index = 0; index < structureMask.Length; index++)
                {
                    structureMask[index] &= conditionMask[index];
                }
            }

            if (!valid)
            {
                continue;
            }

            for (var index = 0; index < structureMask.Length; index++)
            {
                if (!structureMask[index] || !occupied[index])
                {
                    continue;
                }

                var localX = index % EngineConstant.TerrainSetEdgeTiles;
                var localY = index / EngineConstant.TerrainSetEdgeTiles;
                var origin = new TileVector(terrainVertexVector.X + localX, terrainVertexVector.Y + localY);

                // Structures are placed before chunks are carved. Skip origins whose ground
                // will later be removed by caves so trees do not end up floating.
                // 结构在区块雕刻前放置。跳过地面之后会被矿洞挖掉的起点，避免树木等结构悬空。
                if (WindingCaveCarver.IsGroundCarved(terrainSet, dimension,
                        appContext.DataRepository, worldSettings, origin))
                {
                    continue;
                }

                TryPlace(context, definition, generator, origin, terrainSet, worldSettings, occupied);
            }
        }
    }

    private static void TryPlace(StructureGenerationContext context, StructureResource definition,
        IStructureGenerator generator, TileVector origin, TerrainSet terrainSet, WorldSettings worldSettings,
        bool[] occupied)
    {
        var structure = generator.Generate(context, origin, definition);
        if (structure == null || structure.IsEmpty)
        {
            return;
        }

        var terrainVertex = context.TerrainVertexVector;
        var staging = new List<StructurePlacement>();
        foreach (var tile in structure.EnumerateTiles())
        {
            if (!tile.Layer.IsSingleLayer() || string.IsNullOrEmpty(tile.Tile.ResourceId))
            {
                return;
            }

            var worldX = origin.X + tile.X;
            var worldY = origin.Y + tile.Y;
            if (!IsInsideWorld(worldX, worldY, worldSettings))
            {
                return;
            }

            var localX = worldX - terrainVertex.X;
            var localY = worldY - terrainVertex.Y;
            if (localX < 0 || localX >= EngineConstant.TerrainSetEdgeTiles ||
                localY < 0 || localY >= EngineConstant.TerrainSetEdgeTiles)
            {
                // Structures must fit completely inside the current terrain set.
                // 结构必须完整位于当前地形集合内。
                return;
            }

            var index = localY * EngineConstant.TerrainSetEdgeTiles + localX;
            if (!occupied[index])
            {
                return;
            }

            staging.Add(new StructurePlacement(new TileVector(worldX, worldY), tile.Layer, tile.Tile));
        }

        foreach (var placement in staging)
        {
            terrainSet.AddStructureTile(placement);
            var localX = placement.Position.X - terrainVertex.X;
            var localY = placement.Position.Y - terrainVertex.Y;
            occupied[localY * EngineConstant.TerrainSetEdgeTiles + localX] = false;
        }
    }

    private static bool IsInsideWorld(int worldX, int worldY, WorldSettings worldSettings)
    {
        var minX = -worldSettings.Width / 2;
        return worldX >= minX && worldX < minX + worldSettings.Width &&
               worldY >= 0 && worldY < worldSettings.Height;
    }
}
