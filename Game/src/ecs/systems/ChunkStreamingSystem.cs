using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics.Uniform;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>ChunkStreamingSystem</para>
/// <para>围绕相机加载和卸载区块。</para>
/// </summary>
[UsedImplicitly]
public class ChunkStreamingSystem : GameSystem
{
    private const int LoadChunkMargin = 1;
    private const int UnloadChunkMargin = 3;
    private const int MaxChunksPerTick = 2;

    private readonly List<ChunkVertexVector> _desiredChunks = [];
    private readonly List<ChunkVertexVector> _chunksToUnload = [];

    public override int Order => -500;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(CameraComponent), typeof(Transform2D)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        var cameraEntity = GameWorld.CameraEntity.GetValueOrDefault();
        if (!GameWorld.CameraEntity.HasValue || !Entities.IsAlive(cameraEntity) ||
            !Entities.TryGetComponent<Transform2D>(cameraEntity, out var transform) ||
            !Entities.TryGetComponent<CameraComponent>(cameraEntity, out var camera))
        {
            return;
        }

        var zoom = camera.Zoom > 0.0001F ? camera.Zoom : 1.0F;
        var viewSize = RuntimeUniformState.ViewSize;
        var viewWidth = viewSize.X > 0.0F ? viewSize.X : AppContext.GameConfig.Window.Width;
        var viewHeight = viewSize.Y > 0.0F ? viewSize.Y : AppContext.GameConfig.Window.Height;
        if (viewWidth <= 0 || viewHeight <= 0)
        {
            return;
        }

        var halfWidth = viewWidth * 0.5F / zoom;
        var halfHeight = viewHeight * 0.5F / zoom;
        var minTileX = FloorToInt((transform.Position.X - halfWidth) / EngineConstant.TilePixelSize);
        var maxTileX = FloorToInt((transform.Position.X + halfWidth) / EngineConstant.TilePixelSize);
        var minTileY = FloorToInt((transform.Position.Y - halfHeight) / EngineConstant.TilePixelSize);
        var maxTileY = FloorToInt((transform.Position.Y + halfHeight) / EngineConstant.TilePixelSize);

        CollectDesiredChunks(minTileX, minTileY, maxTileX, maxTileY);
        SortDesiredChunks(transform.Position);
        LoadMissingChunks();
        UnloadDistantChunks(transform.Position, halfWidth, halfHeight);
    }

    private void CollectDesiredChunks(int minTileX, int minTileY, int maxTileX, int maxTileY)
    {
        _desiredChunks.Clear();

        var minChunk = new TileVector(minTileX, minTileY).ToChunkVertex();
        var maxChunk = new TileVector(maxTileX, maxTileY).ToChunkVertex();
        var margin = LoadChunkMargin * EngineConstant.ChunkEdgeTiles;

        for (var chunkX = minChunk.X - margin; chunkX <= maxChunk.X + margin;
             chunkX += EngineConstant.ChunkEdgeTiles)
        {
            for (var chunkY = minChunk.Y - margin; chunkY <= maxChunk.Y + margin;
                 chunkY += EngineConstant.ChunkEdgeTiles)
            {
                var chunkVertexVector = new ChunkVertexVector(chunkX, chunkY);
                if (World.IsChunkInsideWorld(chunkVertexVector))
                {
                    _desiredChunks.Add(chunkVertexVector);
                }
            }
        }
    }

    /// <summary>
    /// <para>Load chunks closest to the camera first, so the ground under the player appears immediately.</para>
    /// <para>优先加载相机附近的区块，让玩家脚下的地面尽快出现。</para>
    /// </summary>
    private void SortDesiredChunks(Vector2 cameraPosition)
    {
        _desiredChunks.Sort((left, right) =>
        {
            var leftDistance = GetDistanceSquared(left, cameraPosition);
            var rightDistance = GetDistanceSquared(right, cameraPosition);
            return leftDistance.CompareTo(rightDistance);
        });
    }

    private static float GetDistanceSquared(ChunkVertexVector chunk, Vector2 cameraPosition)
    {
        var halfChunkPixels = EngineConstant.ChunkEdgeTiles * EngineConstant.TilePixelSize * 0.5F;
        var centerX = chunk.X * (float)EngineConstant.TilePixelSize + halfChunkPixels;
        var centerY = chunk.Y * (float)EngineConstant.TilePixelSize + halfChunkPixels;
        var dx = centerX - cameraPosition.X;
        var dy = centerY - cameraPosition.Y;
        return dx * dx + dy * dy;
    }

    private void LoadMissingChunks()
    {
        var generated = 0;
        foreach (var chunkVertexVector in _desiredChunks)
        {
            if (World.GetChunk(chunkVertexVector) != null)
            {
                continue;
            }

            if (generated >= MaxChunksPerTick)
            {
                break;
            }

            generated++;
            World.EnsureChunk(chunkVertexVector);
        }
    }

    private void UnloadDistantChunks(Vector2 cameraPosition, float halfWidth, float halfHeight)
    {
        var margin = UnloadChunkMargin * EngineConstant.ChunkEdgeTiles * EngineConstant.TilePixelSize;
        var keepLeft = cameraPosition.X - halfWidth - margin;
        var keepRight = cameraPosition.X + halfWidth + margin;
        var keepBottom = cameraPosition.Y - halfHeight - margin;
        var keepTop = cameraPosition.Y + halfHeight + margin;

        _chunksToUnload.Clear();
        foreach (var chunkVertexVector in World.DimensionRuntime.LoadedChunks)
        {
            var chunkLeft = chunkVertexVector.X * (float)EngineConstant.TilePixelSize;
            var chunkRight = chunkLeft + EngineConstant.ChunkEdgeTiles * (float)EngineConstant.TilePixelSize;
            var chunkBottom = chunkVertexVector.Y * (float)EngineConstant.TilePixelSize;
            var chunkTop = chunkBottom + EngineConstant.ChunkEdgeTiles * (float)EngineConstant.TilePixelSize;

            if (chunkRight < keepLeft || chunkLeft > keepRight ||
                chunkTop < keepBottom || chunkBottom > keepTop)
            {
                _chunksToUnload.Add(chunkVertexVector);
            }
        }

        foreach (var chunkVertexVector in _chunksToUnload)
        {
            World.DimensionRuntime.UnloadChunk(chunkVertexVector);
        }
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}
