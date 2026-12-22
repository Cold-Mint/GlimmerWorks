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
    public ChunkSystem()
    {
        DependentComponents.Add(typeof(PositionComponent));
        DependentComponents.Add(typeof(ChunkKeepAliveComponent));
    }

    /// <summary>
    /// <para>UpdateVertexVectors</para>
    /// <para>更新活跃的区块和地形的顶点坐标</para>
    /// </summary>
    private void UpdateVertexVectors()
    {
        if (WorldContext == null)
        {
            return;
        }

        foreach (var loadedDimension in WorldContext.GetLoadedDimensions())
        {
            var entities = loadedDimension.EntityManager
                .GetEntitiesWithComponents<PositionComponent, ChunkKeepAliveComponent>();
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
                CoordinateConverter.CoveredTerrains(rect, loadedDimension.TerrainVertexVectors);
            }
        }
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        UpdateVertexVectors();
    }
}