using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Game.Graphics.Rendering;
using JetBrains.Annotations;
using SDL3;

namespace GlimmerWorks.Game.Ecs.Debugging;

/// <summary>
/// <para>ChunkLoadingMapDebugOption</para>
/// <para>在左下角绘制区块加载图，并标记鼠标停留的区块。</para>
/// </summary>
[UsedImplicitly]
public sealed class ChunkLoadingMapDebugOption : IDebugOption
{
    private const int MapColumns = 13;
    private const int MapRows = 9;
    private const int MapCellSize = 16;
    private const int MapMargin = 16;
    private const int MapBottomOffset = 56;

    public bool IsEnabled(DebugConfig config)
    {
        return config.ShowChunkLoadingMap;
    }

    public void Update(DebugDrawContext context)
    {
        var renderer = context.Renderer;
        var viewSize = renderer.ViewSize;
        var mapWidth = MapColumns * MapCellSize;
        var mapHeight = MapRows * MapCellSize;
        var left = MapMargin;
        var top = viewSize.Y - mapHeight - MapBottomOffset;
        var mapBackground = new RectF(left - 4, top - 4, mapWidth + 8, mapHeight + 8);
        context.FooterText = context.AppContext.Localizer[
            "Loaded chunks: {0}",
            context.World.DimensionRuntime.LoadedChunkCount].Value;

        renderer.FillRectangle(mapBackground, new Color(0, 0, 0, 190));
        renderer.DrawRectangle(mapBackground, new Color(255, 255, 255, 180), 1.0F);

        var centerChunk = GetCenterChunk(renderer, context.PlayerPosition);
        SDL.GetMouseState(out var mouseX, out var mouseY);
        var mapRight = left + mapWidth;
        var mapBottom = top + mapHeight;
        var mouseOverMap = mouseX >= left && mouseX < mapRight && mouseY >= top && mouseY < mapBottom;

        for (var row = 0; row < MapRows; row++)
        {
            for (var column = 0; column < MapColumns; column++)
            {
                var chunk = new ChunkVertexVector(
                    centerChunk.X + (column - MapColumns / 2) * EngineConstant.ChunkEdgeTiles,
                    centerChunk.Y + (row - MapRows / 2) * EngineConstant.ChunkEdgeTiles);
                var cell = new RectF(left + column * MapCellSize, top + row * MapCellSize,
                    MapCellSize, MapCellSize);
                var loaded = context.World.GetChunk(chunk) != null;
                renderer.FillRectangle(cell, loaded
                    ? new Color(52, 160, 84, 220)
                    : new Color(32, 32, 32, 210));
                renderer.DrawRectangle(cell, new Color(0, 0, 0, 120), 1.0F);

                if (chunk == centerChunk)
                {
                    renderer.DrawRectangle(cell, new Color(80, 180, 255, 240), 2.0F);
                }

                if (mouseOverMap &&
                    mouseX >= cell.Left && mouseX < cell.Right &&
                    mouseY >= cell.Top && mouseY < cell.Bottom)
                {
                    renderer.DrawRectangle(cell, new Color(255, 220, 60, 255), 2.0F);
                }
            }
        }

    }

    private static ChunkVertexVector GetCenterChunk(Renderer2D renderer, Vector2? playerPosition)
    {
        var position = playerPosition ?? renderer.CameraPosition;
        var tileX = (int)MathF.Floor(position.X / EngineConstant.TilePixelSize);
        var tileY = (int)MathF.Floor(position.Y / EngineConstant.TilePixelSize);
        return new TileVector(tileX, tileY).ToChunkVertex();
    }

}
