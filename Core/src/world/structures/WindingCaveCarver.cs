using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Decorators;
using GlimmerWorks.Core.World.Generator;
using GlimmerWorks.Core.World.Noise;
using GlimmerWorks.Core.World.Terrain;
using GlimmerWorks.Core.World.Tile;
using GlimmerWorks.Core.World.Runtime;
using GlimmerWorks.Core.Mods.Resources.Tile;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Structures;

/// <summary>
/// <para>
/// Carves large winding caves from the surface toward the bottom of the world. A cave seed
/// is chosen on a deterministic world-space grid, then a long descending path wanders left
/// and right with optional side branches. Carving happens per chunk, so caves can span many
/// chunks while remaining stable for a seed. Only the ground layer is cleared; background
/// walls are preserved so caves keep their underground backdrop.
/// </para>
/// <para>
/// 从地表向世界深处雕刻大型蜿蜒矿洞。矿洞种子位于确定性的世界空间网格上，然后生成一条
/// 左右摆动、可带侧支的长距离下降路径。雕刻按区块执行，因此矿洞可以跨越多个区块，并在
/// 同一种子下保持稳定。雕刻只清除地面层，保留背景墙，使矿洞仍具有地下背景。
/// </para>
/// </summary>
public static class WindingCaveCarver
{
    private const int ChanceResolution = 10000;

    public static void Carve(Chunk chunk, ChunkVertexVector chunkVertexVector,
        TerrainSet terrainSet, DimensionResource dimensionResource, DataRepository dataRepository,
        WorldSettings worldSettings)
    {
        if (dimensionResource.Caves.Count == 0)
        {
            return;
        }

        var elevation = CreateSurfaceSampler(dimensionResource, dataRepository, worldSettings);
        var surfaceCache = new Dictionary<int, int>();
        var groundAir = dimensionResource.GetTileRef(TerrainType.Air, TileLayerTypes.Ground);

        foreach (var caveReference in dimensionResource.Caves)
        {
            var cave = dataRepository.Get<CaveResource>(caveReference);
            if (cave == null)
            {
                continue;
            }

            CarveCave(chunk, chunkVertexVector, terrainSet, dimensionResource, worldSettings,
                cave, elevation, surfaceCache, groundAir);
        }
    }

    /// <summary>
    /// <para>
    /// Whether the ground at one world tile will be carved by any cave. Structure placement
    /// uses this to avoid putting trees or other structures on cells that caves remove.
    /// </para>
    /// <para>
    /// 某个世界瓦片处的地面是否会被任意矿洞挖掉。结构放置用它避免把树木等结构放在会被矿洞
    /// 清除的格子上。
    /// </para>
    /// </summary>
    public static bool IsGroundCarved(TerrainSet terrainSet, DimensionResource dimensionResource,
        DataRepository dataRepository, WorldSettings worldSettings, TileVector worldTile)
    {
        if (dimensionResource.Caves.Count == 0 ||
            terrainSet.GetTerrainTile(worldTile).TerrainType != TerrainType.Solid)
        {
            return false;
        }

        var elevation = CreateSurfaceSampler(dimensionResource, dataRepository, worldSettings);
        var surfaceCache = new Dictionary<int, int>();
        foreach (var caveReference in dimensionResource.Caves)
        {
            var cave = dataRepository.Get<CaveResource>(caveReference);
            if (cave == null)
            {
                continue;
            }

            if (CaveCarvesCell(cave, dimensionResource, worldSettings, elevation, surfaceCache,
                    worldTile))
            {
                return true;
            }
        }

        return false;
    }

    private static bool CaveCarvesCell(CaveResource cave, DimensionResource dimensionResource,
        WorldSettings worldSettings, NoiseSampler? elevation, Dictionary<int, int> surfaceCache,
        TileVector worldTile)
    {
        var spacing = System.Math.Max(32, cave.SpacingTiles);
        var radius = System.Math.Clamp(cave.RadiusTiles, 1.0F, 16.0F);
        var amplitude = System.Math.Max(0.0F, cave.HorizontalAmplitudeTiles);
        var branchLength = System.Math.Max(0, cave.BranchLengthTiles);
        var cavernCount = System.Math.Max(0, cave.CavernCount);
        var cavernMaxRadius = System.Math.Max(
            System.Math.Max(1.0F, cave.CavernMinRadiusTiles), cave.CavernMaxRadiusTiles);
        var cavernReach = cavernCount > 0 ? cavernMaxRadius : 0.0F;
        var reach = amplitude * (1.0F + System.Math.Max(0.0F, cave.SecondaryWaveAmplitudeScale)) +
                    System.Math.Max(branchLength, cavernReach) + radius + 8.0F;
        var caveSeed = DeterministicRandom.HashString(
            $"{cave.PackId}:{cave.ResourceId}") ^ (uint)cave.SeedOffset;
        var minSeedX = FloorDiv((int)MathF.Floor(worldTile.X - reach), spacing) * spacing;
        var maxSeedX = CeilDiv(worldTile.X + (int)MathF.Ceiling(reach), spacing) * spacing;

        for (var seedX = minSeedX; seedX <= maxSeedX; seedX += spacing)
        {
            var surface = GetSurfaceHeight(seedX, elevation, surfaceCache, worldSettings,
                dimensionResource);
            var depth = ChooseDepth(cave, seedX, surface, caveSeed, worldSettings.Seed);
            if (depth <= 0)
            {
                continue;
            }

            var hit = false;
            ForEachSeedShape(cave, seedX, surface, depth, caveSeed, worldSettings.Seed, shape =>
            {
                if (!hit && ContainsPoint(worldTile.X, worldTile.Y, shape))
                {
                    hit = true;
                }
            });

            if (hit)
            {
                return true;
            }
        }

        return false;
    }

    private static void CarveCave(Chunk chunk, ChunkVertexVector chunkVertexVector,
        TerrainSet terrainSet, DimensionResource dimensionResource, WorldSettings worldSettings,
        CaveResource cave, NoiseSampler? elevation, Dictionary<int, int> surfaceCache,
        ResourceRef groundAir)
    {
        var spacing = System.Math.Max(32, cave.SpacingTiles);
        var radius = System.Math.Clamp(cave.RadiusTiles, 1.0F, 16.0F);
        var amplitude = System.Math.Max(0.0F, cave.HorizontalAmplitudeTiles);
        var secondaryAmplitudeScale = System.Math.Max(0.0F, cave.SecondaryWaveAmplitudeScale);
        var branchLength = System.Math.Max(0, cave.BranchLengthTiles);
        var cavernCount = System.Math.Max(0, cave.CavernCount);
        var cavernMinRadius = System.Math.Max(1.0F, cave.CavernMinRadiusTiles);
        var cavernMaxRadius = System.Math.Max(cavernMinRadius, cave.CavernMaxRadiusTiles);
        var caveSeed = DeterministicRandom.HashString(
            $"{cave.PackId}:{cave.ResourceId}") ^ (uint)cave.SeedOffset;
        var carved = new bool[EngineConstant.ChunkTileCount];
        var cavernCarved = new bool[EngineConstant.ChunkTileCount];
        var cavernReach = cavernCount > 0 ? cavernMaxRadius : 0.0F;
        var reach = amplitude * (1.0F + secondaryAmplitudeScale) +
                    System.Math.Max(branchLength, cavernReach) + radius + 8.0F;
        var minSeedX = FloorDiv((int)MathF.Floor(chunkVertexVector.X - reach), spacing) * spacing;
        var maxSeedX = CeilDiv(chunkVertexVector.X + EngineConstant.ChunkEdgeTiles + (int)MathF.Ceiling(reach),
            spacing) * spacing;

        for (var seedX = minSeedX; seedX <= maxSeedX; seedX += spacing)
        {
            var surface = GetSurfaceHeight(seedX, elevation, surfaceCache, worldSettings,
                dimensionResource);
            var depth = ChooseDepth(cave, seedX, surface, caveSeed, worldSettings.Seed);
            if (depth <= 0)
            {
                continue;
            }

            ForEachSeedShape(cave, seedX, surface, depth, caveSeed, worldSettings.Seed, shape =>
            {
                if (shape.IsCavern)
                {
                    CarveCavern(chunk, chunkVertexVector, terrainSet, worldSettings, carved,
                        cavernCarved, shape.CenterX, shape.CenterY, shape.RadiusX, shape.RadiusY,
                        shape.Wobble, shape.Phase, groundAir);
                }
                else
                {
                    CarveCircle(chunk, chunkVertexVector, terrainSet, worldSettings, carved,
                        shape.CenterX, shape.CenterY, shape.RadiusX, groundAir);
                }
            });

            PlaceOre(chunk, chunkVertexVector, terrainSet, dimensionResource, worldSettings,
                cave, carved, cavernCarved, elevation, surfaceCache);
        }
    }

    /// <summary>
    /// <para>
    /// Enumerate every tunnel and cavern shape generated by one cave seed. Both actual
    /// carving and structure-placement checks use this so they stay in sync.
    /// </para>
    /// <para>
    /// 枚举一个矿洞种子生成的全部通道与洞室形状。实际雕刻与结构放置检查共用此方法，
    /// 保证判定一致。
    /// </para>
    /// </summary>
    private static void ForEachSeedShape(CaveResource cave, int seedX, int surface, int depth,
        ulong caveSeed, int worldSeed, Action<CaveCarveShape> visitor)
    {
        var radius = System.Math.Clamp(cave.RadiusTiles, 1.0F, 16.0F);
        var amplitude = System.Math.Max(0.0F, cave.HorizontalAmplitudeTiles);
        var waveLength = System.Math.Max(8.0F, cave.WaveLengthTiles);
        var secondaryAmplitudeScale = System.Math.Max(0.0F, cave.SecondaryWaveAmplitudeScale);
        var secondaryWaveLengthScale = System.Math.Max(0.01F, cave.SecondaryWaveLengthScale);
        var radiusVariation = System.Math.Clamp(cave.RadiusVariation, 0.0F, 1.0F);
        var entranceRadiusMultiplier = System.Math.Max(0.0F, cave.EntranceRadiusMultiplier);
        var branchCount = System.Math.Max(0, cave.BranchCount);
        var branchLength = System.Math.Max(0, cave.BranchLengthTiles);
        var branchRadiusScale = System.Math.Max(0.0F, cave.BranchRadiusScale);
        var branchDescent = System.Math.Max(0.0F, cave.BranchDescentPerTile);
        var cavernCount = System.Math.Max(0, cave.CavernCount);
        var cavernMinRadius = System.Math.Max(1.0F, cave.CavernMinRadiusTiles);
        var cavernMaxRadius = System.Math.Max(cavernMinRadius, cave.CavernMaxRadiusTiles);
        var cavernHeightScale = System.Math.Clamp(cave.CavernHeightScale, 0.1F, 4.0F);
        var cavernMinDepth = System.Math.Max(0, cave.CavernMinDepthTiles);
        var cavernMaxDepth = System.Math.Max(cavernMinDepth, cave.CavernMaxDepthTiles);
        var cavernWobble = System.Math.Clamp(cave.CavernWobble, 0.0F, 1.0F);

        var phase = UnitValue(caveSeed, seedX, 0, worldSeed, 11) * MathF.Tau;
        var path = new (int X, int Y)[depth + 1];
        for (var step = 0; step <= depth; step++)
        {
            var centerX = seedX +
                          amplitude * MathF.Sin(step / waveLength * MathF.Tau + phase) +
                          amplitude * secondaryAmplitudeScale *
                          MathF.Sin(step / (waveLength * secondaryWaveLengthScale) *
                                    MathF.Tau + phase * 1.7F);
            var centerY = surface - step;
            var nodeRadius = radius * (1.0F - radiusVariation * 0.5F +
                                       radiusVariation * UnitValue(caveSeed, seedX, step,
                                           worldSeed, 23));
            if (step < 3)
            {
                nodeRadius *= entranceRadiusMultiplier;
            }

            var nodeX = (int)MathF.Round(centerX);
            path[step] = (nodeX, centerY);
            visitor(new CaveCarveShape(nodeX, centerY, nodeRadius, nodeRadius, 0.0F, 0.0F,
                false));
        }

        for (var branchIndex = 0; branchIndex < branchCount && branchLength > 0; branchIndex++)
        {
            var startStep = System.Math.Clamp(
                (int)(depth * (0.3F + 0.18F * branchIndex)), 0, depth);
            var start = path[startStep];
            var direction = UnitValue(caveSeed, seedX, startStep, worldSeed,
                31 + branchIndex) < 0.5F ? -1 : 1;
            var length = System.Math.Max(4,
                (int)MathF.Round(branchLength *
                                 (0.7F + UnitValue(caveSeed, seedX, branchIndex,
                                     worldSeed, 41) * 0.6F)));
            var branchPhase = UnitValue(caveSeed, seedX, branchIndex, worldSeed, 53) * MathF.Tau;

            for (var step = 1; step <= length; step++)
            {
                var branchX = start.X + direction * (int)MathF.Round(step * 0.85F) +
                              (int)MathF.Round(MathF.Sin(step * 0.28F + branchPhase) * 2.0F);
                var branchY = start.Y - (int)MathF.Round(step * branchDescent);
                var branchRadius = radius * branchRadiusScale;
                visitor(new CaveCarveShape(branchX, branchY, branchRadius, branchRadius, 0.0F,
                    0.0F, false));
            }
        }

        for (var cavernIndex = 0; cavernIndex < cavernCount; cavernIndex++)
        {
            var fraction = (cavernIndex + 1.0F) / (cavernCount + 1.0F);
            var jitter = (UnitValue(caveSeed, seedX, cavernIndex, worldSeed, 71) - 0.5F) * 0.12F;
            var targetDepth = cavernMinDepth +
                              (cavernMaxDepth - cavernMinDepth) *
                              System.Math.Clamp(fraction + jitter, 0.0F, 1.0F);
            var step = System.Math.Clamp((int)MathF.Round(targetDepth), 0, depth);
            var center = path[step];
            var cavernRadius = cavernMinRadius +
                               UnitValue(caveSeed, seedX, cavernIndex, worldSeed, 83) *
                               (cavernMaxRadius - cavernMinRadius);
            var verticalRadius = cavernRadius * cavernHeightScale *
                                 (0.85F + UnitValue(caveSeed, seedX, cavernIndex,
                                     worldSeed, 97) * 0.3F);
            var cavernPhase = UnitValue(caveSeed, seedX, cavernIndex, worldSeed, 109) *
                              MathF.Tau;
            visitor(new CaveCarveShape(center.X, center.Y, cavernRadius, verticalRadius,
                cavernWobble, cavernPhase, true));
        }
    }

    private static bool ContainsPoint(int worldX, int worldY, CaveCarveShape shape)
    {
        var radiusX = System.Math.Max(1.0F, shape.RadiusX);
        var radiusY = System.Math.Max(1.0F, shape.RadiusY);
        var dx = (worldX - shape.CenterX) / radiusX;
        var dy = (worldY - shape.CenterY) / radiusY;
        var angle = MathF.Atan2(dy, dx);
        var wobbleScale = 1.0F + shape.Wobble *
            (0.55F * MathF.Sin(angle * 3.0F + shape.Phase) +
             0.30F * MathF.Sin(angle * 5.0F - shape.Phase * 1.7F));
        return dx * dx + dy * dy <= wobbleScale * wobbleScale;
    }

    private readonly record struct CaveCarveShape(int CenterX, int CenterY, float RadiusX,
        float RadiusY, float Wobble, float Phase, bool IsCavern);

    private static int ChooseDepth(CaveResource cave, int seedX, int surface, ulong caveSeed,
        int worldSeed)
    {
        var minDepth = System.Math.Max(1, cave.MinDepthTiles);
        var maxDepth = System.Math.Max(minDepth, cave.MaxDepthTiles);
        var chosen = minDepth + DeterministicRandom.NextIndex(maxDepth - minDepth + 1,
            worldSeed, seedX, 0, 0, 0, 0, caveSeed ^ 0x9E3779B97F4A7C15UL);
        return System.Math.Min(chosen, System.Math.Max(1, surface - 2));
    }

    private static void CarveCircle(Chunk chunk, ChunkVertexVector chunkVertexVector,
        TerrainSet terrainSet, WorldSettings worldSettings, bool[] carved, int centerX, int centerY,
        float radius, ResourceRef groundAir)
    {
        CarveEllipse(chunk, chunkVertexVector, terrainSet, worldSettings, carved, null,
            centerX, centerY, radius, radius, 0.0F, 0.0F, groundAir);
    }

    private static void CarveCavern(Chunk chunk, ChunkVertexVector chunkVertexVector,
        TerrainSet terrainSet, WorldSettings worldSettings, bool[] carved, bool[] cavernCarved,
        int centerX, int centerY, float radiusX, float radiusY, float wobble, float phase,
        ResourceRef groundAir)
    {
        CarveEllipse(chunk, chunkVertexVector, terrainSet, worldSettings, carved, cavernCarved,
            centerX, centerY, radiusX, radiusY, wobble, phase, groundAir);
    }

    private static void CarveEllipse(Chunk chunk, ChunkVertexVector chunkVertexVector,
        TerrainSet terrainSet, WorldSettings worldSettings, bool[] carved, bool[]? tagged,
        int centerX, int centerY, float radiusX, float radiusY, float wobble, float phase,
        ResourceRef groundAir)
    {
        radiusX = System.Math.Max(1.0F, radiusX);
        radiusY = System.Math.Max(1.0F, radiusY);
        var radiusXCeil = (int)MathF.Ceiling(radiusX);
        var radiusYCeil = (int)MathF.Ceiling(radiusY);
        var minWorldX = System.Math.Max(centerX - radiusXCeil, chunkVertexVector.X);
        var maxWorldX = System.Math.Min(centerX + radiusXCeil,
            chunkVertexVector.X + EngineConstant.ChunkEdgeTiles - 1);
        var minWorldY = System.Math.Max(centerY - radiusYCeil,
            System.Math.Max(1, chunkVertexVector.Y));
        var maxWorldY = System.Math.Min(centerY + radiusYCeil,
            System.Math.Min(worldSettings.Height - 1,
                chunkVertexVector.Y + EngineConstant.ChunkEdgeTiles - 1));
        var shape = new CaveCarveShape(centerX, centerY, radiusX, radiusY, wobble, phase, tagged != null);
        for (var worldY = minWorldY; worldY <= maxWorldY; worldY++)
        {
            for (var worldX = minWorldX; worldX <= maxWorldX; worldX++)
            {
                if (!ContainsPoint(worldX, worldY, shape))
                {
                    continue;
                }

                var localX = worldX - chunkVertexVector.X;
                var localY = worldY - chunkVertexVector.Y;

                var index = localY * EngineConstant.ChunkEdgeTiles + localX;
                if (carved[index])
                {
                    continue;
                }

                var terrainTile = terrainSet.GetTerrainTile(
                    chunkVertexVector.ToTerrainRelative(
                        new ChunkRelativeVector((uint)localX, (uint)localY)));
                if (terrainTile.TerrainType != TerrainType.Solid)
                {
                    continue;
                }

                // Only clear the blocking ground layer. Background wall and decoration layers
                // stay in place so caves keep their dirt/stone wall backdrop.
                // 只清除会阻挡移动的地面层。背景墙与背景装饰层保持不变，让矿洞保留泥土/石头
                // 背景墙。
                SetAir(chunk, TileLayerTypes.Ground,
                    new ChunkRelativeVector((uint)localX, (uint)localY), groundAir);
                carved[index] = true;
                if (tagged != null)
                {
                    tagged[index] = true;
                }
            }
        }
    }

    private static void PlaceOre(Chunk chunk, ChunkVertexVector chunkVertexVector,
        TerrainSet terrainSet, DimensionResource dimensionResource, WorldSettings worldSettings,
        CaveResource cave, bool[] carved, bool[] cavernCarved, NoiseSampler? elevation,
        Dictionary<int, int> surfaceCache)
    {
        if (carved.Length == 0)
        {
            return;
        }

        var chance = System.Math.Clamp(cave.OreChance, 0.0F, 1.0F);
        if (chance <= 0.0F)
        {
            return;
        }

        var threshold = (int)MathF.Round(chance * ChanceResolution);
        var cavernChance = System.Math.Clamp(
            chance * System.Math.Max(0.0F, cave.CavernOreChanceMultiplier), 0.0F, 1.0F);
        var cavernThreshold = (int)MathF.Round(cavernChance * ChanceResolution);
        var minDepth = System.Math.Max(0, cave.OreMinDepthTiles);
        var maxDepth = System.Math.Max(minDepth, cave.OreMaxDepthTiles);
        var oreSeed = DeterministicRandom.HashString($"{cave.PackId}:{cave.ResourceId}:ore") ^
                      (uint)cave.SeedOffset;

        for (var localY = 0; localY < EngineConstant.ChunkEdgeTiles; localY++)
        {
            for (var localX = 0; localX < EngineConstant.ChunkEdgeTiles; localX++)
            {
                var index = localY * EngineConstant.ChunkEdgeTiles + localX;
                if (carved[index] || !HasCarvedNeighbor(carved, localX, localY))
                {
                    continue;
                }

                var worldX = chunkVertexVector.X + localX;
                var worldY = chunkVertexVector.Y + localY;
                var terrainTile = terrainSet.GetTerrainTile(
                    chunkVertexVector.ToTerrainRelative(
                        new ChunkRelativeVector((uint)localX, (uint)localY)));
                if (terrainTile.TerrainType != TerrainType.Solid)
                {
                    continue;
                }

                var surface = GetSurfaceHeight(worldX, elevation, surfaceCache, worldSettings,
                    dimensionResource);
                var depth = surface - worldY;
                if (depth < minDepth || depth > maxDepth)
                {
                    continue;
                }

                var neighborIsCavern = HasTaggedNeighbor(cavernCarved, localX, localY);
                var roll = DeterministicRandom.NextIndex(ChanceResolution, worldSettings.Seed,
                    worldX, worldY, 0, 0, (int)TileLayerTypes.Ground, oreSeed);
                if (roll >= (neighborIsCavern ? cavernThreshold : threshold))
                {
                    continue;
                }

                var chunkRelativeVector = new ChunkRelativeVector((uint)localX, (uint)localY);
                var status = chunk.GetTileStatus(TileLayerTypes.Ground, chunkRelativeVector);
                var tileResource = status.TileResource;
                if (tileResource == null)
                {
                    continue;
                }

                if (!tileResource.CanBreak)
                {
                    continue;
                }

                chunk.SetTileStatus(TileLayerTypes.Ground, chunkRelativeVector, status with
                {
                    TileResourceRef = cave.OreTile.Clone(),
                    TileResource = null,
                    CollisionMask = TileCollisionMask.None,
                });
            }
        }
    }

    private static bool HasCarvedNeighbor(bool[] carved, int localX, int localY)
    {
        return (localX > 0 && carved[localY * EngineConstant.ChunkEdgeTiles + localX - 1]) ||
               (localX < EngineConstant.ChunkEdgeTiles - 1 &&
                carved[localY * EngineConstant.ChunkEdgeTiles + localX + 1]) ||
               (localY > 0 && carved[(localY - 1) * EngineConstant.ChunkEdgeTiles + localX]) ||
               (localY < EngineConstant.ChunkEdgeTiles - 1 &&
                carved[(localY + 1) * EngineConstant.ChunkEdgeTiles + localX]);
    }

    private static bool HasTaggedNeighbor(bool[] tagged, int localX, int localY)
    {
        return (localX > 0 && tagged[localY * EngineConstant.ChunkEdgeTiles + localX - 1]) ||
               (localX < EngineConstant.ChunkEdgeTiles - 1 &&
                tagged[localY * EngineConstant.ChunkEdgeTiles + localX + 1]) ||
               (localY > 0 && tagged[(localY - 1) * EngineConstant.ChunkEdgeTiles + localX]) ||
               (localY < EngineConstant.ChunkEdgeTiles - 1 &&
                tagged[(localY + 1) * EngineConstant.ChunkEdgeTiles + localX]);
    }

    private static void SetAir(Chunk chunk, TileLayerTypes layer, ChunkRelativeVector localPosition,
        ResourceRef airRef)
    {
        if (string.IsNullOrEmpty(airRef.ResourceId))
        {
            return;
        }

        var status = chunk.GetTileStatus(layer, localPosition);
        chunk.SetTileStatus(layer, localPosition, status with
        {
            TileResourceRef = airRef.Clone(),
            TileResource = null,
            CollisionMask = TileCollisionMask.None,
            IsLargeTilePart = false,
            LargeTileOrigin = default
        });
    }

    private static NoiseSampler? CreateSurfaceSampler(DimensionResource dimension,
        DataRepository dataRepository, WorldSettings worldSettings)
    {
        var noise = dataRepository.Get<NoiseResource>(dimension.ElevationNoise);
        return noise == null ? null : NoiseSampler.Create(noise, worldSettings.Seed);
    }

    private static int GetSurfaceHeight(int worldX, NoiseSampler? elevation,
        Dictionary<int, int> cache, WorldSettings worldSettings, DimensionResource dimension)
    {
        if (cache.TryGetValue(worldX, out var cached))
        {
            return cached;
        }

        var ratio = elevation?.SampleNormalized(worldX, 0.0F) ?? 0.5F;
        var minPeak = dimension.MinPeakRatio;
        var maxPeak = System.Math.Max(minPeak, dimension.MaxPeakRatio);
        var surface = (int)(worldSettings.Height * minPeak +
                            worldSettings.Height * (maxPeak - minPeak) * ratio);
        surface = System.Math.Clamp(surface, 0, worldSettings.Height - 1);
        cache[worldX] = surface;
        return surface;
    }

    private static int FloorDiv(int value, int divisor)
    {
        var quotient = value / divisor;
        var remainder = value % divisor;
        return remainder < 0 ? quotient - 1 : quotient;
    }

    private static int CeilDiv(int value, int divisor)
    {
        return -FloorDiv(-value, divisor);
    }

    private static float UnitValue(ulong seed, int x, int y, int worldSeed, int salt)
    {
        return DeterministicRandom.NextIndex(1_000_000, worldSeed, x, y, 0, 0, salt, seed) /
               1_000_000.0F;
    }
}
