using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.World.Ecs.components;
using JetBrains.Annotations;

namespace GlimmerWorks.Core.World.Ecs.Systems;

/// <summary>
/// <para>Chunk system, responsible for scheduling the creation and destruction of chunk.</para>
/// <para>区块系统，负责区块的生成和销毁调度。</para>
/// </summary>
[UsedImplicitly]
internal class ChunkSystem : System
{
    private readonly List<LoadedDimension> _loadedDimensions = [];

    public ChunkSystem()
    {
        DependentComponents.Add(typeof(PositionComponent));
        DependentComponents.Add(typeof(ChunkKeepAliveComponent));
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        if (WorldContext == null)
        {
            return;
        }

        WorldContext.Archive.ListLoadedDimensions(_loadedDimensions);
        foreach (var loadedDimension in _loadedDimensions)
        {
            HandleDimension(loadedDimension);
        }
    }

    private void HandleDimension(LoadedDimension loadedDimension)
    {
        loadedDimension.TerrainManager.BeginTick();
        var entities = loadedDimension.EntityManager
            .GetEntitiesWithComponents<PositionComponent, ChunkKeepAliveComponent>();
        loadedDimension.ChunkVertexHashSet.Clear();
        foreach (var entity in entities)
        {
            ref var chunkKeepAliveComponent =
                ref loadedDimension.EntityManager.GetComponent<ChunkKeepAliveComponent>(entity);
            ref var positionComponent =
                ref loadedDimension.EntityManager.GetComponent<PositionComponent>(entity);
            var baseRect = chunkKeepAliveComponent.Rect;
            var position = positionComponent.Position;
            var rect = baseRect with
            {
                X = baseRect.X + position.X,
                Y = baseRect.Y + position.Y,
            };
            CoordinateConverter.CoveredChunks(rect, loadedDimension.ChunkVertexHashSet);
            
        }
        foreach (var chunkVertexVector in loadedDimension.ChunkVertexHashSet)
        {
            
            loadedDimension.TerrainManager.LoadTerrainBlock(chunkVertexVector.ToTerrainVertex());
        }

        loadedDimension.TerrainManager.ClearInactiveTerrain();
    }
}