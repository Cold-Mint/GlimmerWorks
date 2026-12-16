using System.Numerics;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Mods;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>SpriteRenderSystem</para>
/// <para>绘制世界空间中的精灵与生物部件。没有材质时使用纯色矩形占位。</para>
/// </summary>
[UsedImplicitly]
public class SpriteRenderSystem : GameSystem
{
    private readonly List<(Entity Entity, SpriteComponent Sprite, Vector2 Offset)> _sprites = [];

    public override int Order => 100;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(Transform2D), typeof(SpriteComponent)];

    public override void OnDraw(Renderer2D renderer)
    {
        // ECS is owned by the tick thread. The snapshot is the only safe source here.
        // ECS 由 Tick 线程持有，渲染线程只能读取快照。
        var snapshot = GameWorld.RenderSnapshot.Current;
        _sprites.Clear();
        foreach (var (entity, sprite) in snapshot.Sprites)
        {
            _sprites.Add((entity, sprite, Vector2.Zero));
        }

        foreach (var part in snapshot.PartSprites)
        {
            _sprites.Add((part.Owner, part.Sprite, part.Offset));
        }

        _sprites.Sort(static (left, right) => left.Sprite.ZOrder.CompareTo(right.Sprite.ZOrder));

        var alpha = renderer.InterpolationAlpha;
        foreach (var (entity, sprite, offset) in _sprites)
        {
            var size = sprite.Size;
            if (size.X <= 0 || size.Y <= 0)
            {
                continue;
            }

            if (!snapshot.Transforms.TryGetValue(entity, out var renderTransform))
            {
                continue;
            }

            var position = renderTransform.Interpolate(alpha) + offset;
            if (sprite.TrailLength > 0.0F)
            {
                DrawTrail(renderer, position, sprite);
            }

            if (sprite.MaterialLayers is { Count: > 0 } materialLayers)
            {
                var scale = sprite.MaterialScale > 0.0001F ? sprite.MaterialScale : 1.0F;
                var layerTint = sprite.Tint == new Color(255, 255, 255, 255)
                    ? (Color?)null
                    : sprite.Tint;
                foreach (var layer in materialLayers)
                {
                    var material = renderer.LoadMaterial(layer.Material);
                    if (material?.Texture is not { Width: > 0, Height: > 0 } texture)
                    {
                        continue;
                    }

                    var layerWidth = texture.Width * scale;
                    var layerHeight = texture.Height * scale;
                    var layerOffset = new Vector2(layer.OffsetPixels.X, layer.OffsetPixels.Y) * scale;
                    if (MathF.Abs(sprite.RotationDegrees) > 0.0001F)
                    {
                        layerOffset = RotateVector(layerOffset, sprite.RotationDegrees);
                    }

                    var layerRect = new WorldRect(
                        position.X + layerOffset.X - layerWidth * 0.5F,
                        position.Y + layerOffset.Y - layerHeight * 0.5F,
                        layerWidth,
                        layerHeight);
                    renderer.DrawMaterialWorld(material, layerRect, layerTint,
                        rotationDegrees: sprite.RotationDegrees);
                }

                continue;
            }

            var worldRect = new WorldRect(
                position.X - size.X * 0.5F,
                position.Y - size.Y * 0.5F,
                size.X,
                size.Y);

            if (sprite.Material is { } materialRef)
            {
                var material = renderer.LoadMaterial(materialRef);
                // White is the neutral tint: let the material apply its own color.
                // 白色视为中性染色：让材质使用自己的默认颜色。
                var tint = sprite.Tint == new Color(255, 255, 255) ? (Color?)null : sprite.Tint;
                renderer.DrawMaterialWorld(material, worldRect, tint,
                    rotationDegrees: sprite.RotationDegrees);
                continue;
            }

            renderer.FillWorldRectangle(worldRect, sprite.Tint);
        }
    }

    private static void DrawTrail(Renderer2D renderer, Vector2 position, SpriteComponent sprite)
    {
        var radians = sprite.RotationDegrees * (MathF.PI / 180.0F);
        // Texture top is the facing direction (+Y rotated counter-clockwise).
        // 纹理上方为朝向方向（+Y 逆时针旋转后的方向）。
        var forward = new Vector2(-MathF.Sin(radians), MathF.Cos(radians));
        var scale = sprite.MaterialScale > 0.0001F ? sprite.MaterialScale : 1.0F;
        var trailLength = MathF.Max(0.0F, sprite.TrailLength) * scale;
        if (trailLength <= 0.0001F)
        {
            return;
        }

        var head = position;
        var tail = position - forward * trailLength;
        var screenHead = renderer.WorldToScreen(new WorldRect(head.X, head.Y, 0.0F, 0.0F));
        var screenTail = renderer.WorldToScreen(new WorldRect(tail.X, tail.Y, 0.0F, 0.0F));
        var headPoint = new Vector2(screenHead.Left, screenHead.Top);
        var tailPoint = new Vector2(screenTail.Left, screenTail.Top);
        var trailColor = sprite.TrailColor;
        var baseThickness = MathF.Max(1.0F,
            MathF.Max(1.0F, sprite.Size.X) * 0.28F * renderer.CameraZoom);
        const int segments = 3;
        for (var segment = 0; segment < segments; segment++)
        {
            var t0 = segment / (float)segments;
            var t1 = (segment + 1) / (float)segments;
            var start = Vector2.Lerp(tailPoint, headPoint, t0);
            var end = Vector2.Lerp(tailPoint, headPoint, t1);
            var alphaRatio = (segment + 1) / (float)segments;
            var alpha = (byte)Math.Clamp(
                (int)MathF.Round(trailColor.A * alphaRatio), 0, 255);
            var color = new Color(trailColor.R, trailColor.G, trailColor.B, alpha);
            renderer.DrawLine(start, end, color,
                MathF.Max(1.0F, baseThickness * alphaRatio));
        }
    }

    private static Vector2 RotateVector(Vector2 vector, float degrees)
    {
        var radians = degrees * (MathF.PI / 180.0F);
        var cosine = MathF.Cos(radians);
        var sine = MathF.Sin(radians);
        return new Vector2(
            vector.X * cosine - vector.Y * sine,
            vector.X * sine + vector.Y * cosine);
    }
}