using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Game.Graphics.Rendering;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.Debugging;

/// <summary>
/// <para>ChunkBoundsDebugOption</para>
/// <para>在屏幕上绘制可见区块边界。</para>
/// </summary>
[UsedImplicitly]
public sealed class ChunkBoundsDebugOption : IDebugOption
{
    public bool IsEnabled(DebugConfig config)
    {
        return config.ShowChunkBounds;
    }

    public void Update(DebugDrawContext context)
    {
        var renderer = context.Renderer;
        var viewSize = renderer.ViewSize;
        var zoom = renderer.CameraZoom > 0.0001F ? renderer.CameraZoom : 1.0F;
        var worldWidth = viewSize.X / zoom;
        var worldHeight = viewSize.Y / zoom;
        var camera = renderer.CameraPosition;
        var left = camera.X - worldWidth * 0.5F;
        var bottom = camera.Y - worldHeight * 0.5F;
        var chunkPixels = EngineConstant.ChunkEdgeTiles * EngineConstant.TilePixelSize;

        var startX = FloorToMultiple(left, chunkPixels);
        var startY = FloorToMultiple(bottom, chunkPixels);
        var endX = left + worldWidth;
        var endY = bottom + worldHeight;
        var color = new Color(70, 210, 110, 150);

        for (var x = startX; x <= endX; x += chunkPixels)
        {
            for (var y = startY; y <= endY; y += chunkPixels)
            {
                var worldRect = new WorldRect(x, y, chunkPixels, chunkPixels);
                renderer.DrawRectangle(renderer.WorldToScreen(worldRect), color);
            }
        }
    }

    private static int FloorToMultiple(float value, int step)
    {
        return (int)MathF.Floor(value / step) * step;
    }
}