using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Game.Graphics.Rendering;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.Debugging;

/// <summary>
/// <para>CollisionBoxesDebugOption</para>
/// <para>绘制可见瓦片的碰撞盒与玩家碰撞盒。仅在调试模式下运行。</para>
/// </summary>
[UsedImplicitly]
public sealed class CollisionBoxesDebugOption : IDebugOption
{
    private const int ViewMarginTiles = 2;

    private readonly HashSet<(float Left, float Bottom, float Right, float Top)> _drawnBoxes = [];

    public bool IsEnabled(DebugConfig config)
    {
        return config.ShowCollisionBoxes;
    }

    public void Update(DebugDrawContext context)
    {
        var renderer = context.Renderer;
        var viewSize = renderer.ViewSize;
        if (viewSize.X <= 0.0F || viewSize.Y <= 0.0F)
        {
            return;
        }

        var zoom = renderer.CameraZoom > 0.0001F ? renderer.CameraZoom : 1.0F;
        var halfWidth = viewSize.X * 0.5F / zoom;
        var halfHeight = viewSize.Y * 0.5F / zoom;
        var camera = renderer.CameraPosition;
        var left = camera.X - halfWidth;
        var bottom = camera.Y - halfHeight;
        var right = camera.X + halfWidth;
        var top = camera.Y + halfHeight;

        var minTileX = FloorToInt(left / EngineConstant.TilePixelSize) - ViewMarginTiles;
        var maxTileX = FloorToInt(right / EngineConstant.TilePixelSize) + ViewMarginTiles;
        var minTileY = FloorToInt(bottom / EngineConstant.TilePixelSize) - ViewMarginTiles;
        var maxTileY = FloorToInt(top / EngineConstant.TilePixelSize) + ViewMarginTiles;

        var tileColor = new Color(64, 220, 255, 230);
        var tileFill = new Color(64, 220, 255, 32);
        _drawnBoxes.Clear();

        for (var tileY = minTileY; tileY <= maxTileY; tileY++)
        {
            for (var tileX = minTileX; tileX <= maxTileX; tileX++)
            {
                var box = context.World.GetTileCollisionBox(new TileVector(tileX, tileY));
                if (box is not { } collisionBox || !collisionBox.HasArea)
                {
                    continue;
                }

                if (!_drawnBoxes.Add((collisionBox.Left, collisionBox.Bottom,
                        collisionBox.Right, collisionBox.Top)))
                {
                    continue;
                }

                var worldRect = new WorldRect(
                    collisionBox.Left,
                    collisionBox.Bottom,
                    collisionBox.Width,
                    collisionBox.Height);
                renderer.FillWorldRectangle(worldRect, tileFill);
                renderer.DrawRectangle(renderer.WorldToScreen(worldRect), tileColor, 1.5F);
            }
        }

        DrawPlayerBox(context, renderer);
    }

    private static void DrawPlayerBox(DebugDrawContext context, Renderer2D renderer)
    {
        if (context.PlayerPosition is not { } position ||
            context.PlayerBodySize.X <= 0 || context.PlayerBodySize.Y <= 0)
        {
            return;
        }

        var worldRect = new WorldRect(
            position.X - context.PlayerBodySize.X * 0.5F,
            position.Y - context.PlayerBodySize.Y * 0.5F,
            context.PlayerBodySize.X,
            context.PlayerBodySize.Y);
        renderer.FillWorldRectangle(worldRect, new Color(255, 170, 64, 48));
        renderer.DrawRectangle(renderer.WorldToScreen(worldRect), new Color(255, 170, 64, 240), 2.0F);
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}
