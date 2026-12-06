using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Game.Graphics.Rendering;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.Debugging;

/// <summary>
/// <para>TerrainBoundsDebugOption</para>
/// <para>在屏幕上绘制可见地形集合边界。</para>
/// </summary>
[UsedImplicitly]
public sealed class TerrainBoundsDebugOption : IDebugOption
{
    public bool IsEnabled(DebugConfig config)
    {
        return config.ShowTerrainBounds;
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
        var terrainPixels = EngineConstant.TerrainSetEdgeTiles * EngineConstant.TilePixelSize;

        var startX = FloorToMultiple(left, terrainPixels);
        var startY = FloorToMultiple(bottom, terrainPixels);
        var endX = left + worldWidth;
        var endY = bottom + worldHeight;
        var color = new Color(255, 160, 60, 190);

        for (var x = startX; x <= endX; x += terrainPixels)
        {
            for (var y = startY; y <= endY; y += terrainPixels)
            {
                var worldRect = new WorldRect(x, y, terrainPixels, terrainPixels);
                renderer.DrawRectangle(renderer.WorldToScreen(worldRect), color, 2.0F);
            }
        }
    }

    private static int FloorToMultiple(float value, int step)
    {
        return (int)MathF.Floor(value / step) * step;
    }
}