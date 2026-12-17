using System.Numerics;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Visual.Graphics.Rendering;
using GlimmerWorks.Visual.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Ecs.systems;

/// <summary>
/// <para>
/// Draws the visible sky behind the world: a time-of-day gradient, stars at night, and
/// sun/moon paths that rise and set across the screen as the day advances.
/// </para>
/// <para>
/// 在世界后方绘制可见天空：随时间变化的渐变、夜晚的星星，以及随白昼推进在屏幕上东升西落
/// 的太阳和月亮。
/// </para>
/// </summary>
[UsedImplicitly]
public class SkyRenderSystem : GameSystem
{
    private const int GradientBands = 48;
    private const int StarCount = 90;
    private const int CircleSegments = 32;

    private static readonly SkyGradientKeyframeResource[] DefaultGradient =
    [
        new()
        {
            Time = 0.0F, TopR = 4, TopG = 8, TopB = 24,
            BottomR = 12, BottomG = 24, BottomB = 52, NightFactor = 1.0F
        },
        new()
        {
            Time = 0.22F, TopR = 12, TopG = 22, TopB = 50,
            BottomR = 46, BottomG = 52, BottomB = 82, NightFactor = 0.85F
        },
        new()
        {
            Time = 0.28F, TopR = 35, TopG = 68, TopB = 120,
            BottomR = 232, BottomG = 126, BottomB = 73, NightFactor = 0.25F
        },
        new()
        {
            Time = 0.50F, TopR = 55, TopG = 130, TopB = 200,
            BottomR = 148, BottomG = 199, BottomB = 226, NightFactor = 0.0F
        },
        new()
        {
            Time = 0.72F, TopR = 44, TopG = 64, TopB = 120,
            BottomR = 232, BottomG = 130, BottomB = 72, NightFactor = 0.25F
        },
        new()
        {
            Time = 0.78F, TopR = 14, TopG = 22, TopB = 50,
            BottomR = 60, BottomG = 40, BottomB = 66, NightFactor = 0.85F
        },
        new()
        {
            Time = 1.0F, TopR = 4, TopG = 8, TopB = 24,
            BottomR = 12, BottomG = 24, BottomB = 52, NightFactor = 1.0F
        }
    ];

    private static readonly Vector3[] Stars = CreateStars();

    /// <summary>
    /// <para>Draw after the camera is updated and before world tile layers.</para>
    /// <para>在相机更新之后、世界瓦片层之前绘制。</para>
    /// </summary>
    public override int Order => -50;

    public override void OnDraw(Renderer2D renderer)
    {
        var view = renderer.ViewSize;
        if (view.X <= 0.0F || view.Y <= 0.0F)
        {
            return;
        }

        var snapshot = GameWorld.RenderSnapshot.Current;
        var time = snapshot.TimeOfDay;
        if (time < 0.0F)
        {
            time = World.Dimension.Lighting.StartTime;
        }

        var sky = SampleSky(World.Dimension.Lighting, time);
        DrawGradient(renderer, view, sky);
        DrawStars(renderer, view, sky, time);
        DrawSun(renderer, view, time);
        DrawMoon(renderer, view, time, sky);
    }

    private static void DrawGradient(Renderer2D renderer, Vector2 view, SkySample sky)
    {
        var bandHeight = view.Y / GradientBands;
        for (var band = 0; band < GradientBands; band++)
        {
            var factor = band / (float)(GradientBands - 1);
            var color = LerpColor(sky.Top, sky.Bottom, factor);
            renderer.FillRectangle(
                new RectF(0.0F, band * bandHeight, view.X, bandHeight + 1.0F),
                color);
        }
    }

    private static void DrawStars(Renderer2D renderer, Vector2 view, SkySample sky, float time)
    {
        if (sky.NightFactor <= 0.01F)
        {
            return;
        }

        var pixelScale = MathF.Max(1.0F, view.Y / 720.0F);
        foreach (var star in Stars)
        {
            var twinkle = 0.65F + 0.35F * MathF.Sin(time * MathF.Tau * 2.0F + star.Z * 17.0F);
            var alpha = (int)MathF.Round(Math.Clamp(sky.NightFactor * star.Z * twinkle, 0.0F, 1.0F) * 230.0F);
            if (alpha <= 0)
            {
                continue;
            }

            var size = (1.0F + star.Z * 1.8F) * pixelScale;
            renderer.FillRectangle(
                new RectF(star.X * view.X, star.Y * view.Y * 0.5F, size, size),
                new Color(235, 242, 255, alpha));
        }
    }

    private static void DrawSun(Renderer2D renderer, Vector2 view, float time)
    {
        var dayProgress = (time - 0.25F) / 0.5F;
        if (dayProgress < 0.0F || dayProgress > 1.0F)
        {
            return;
        }

        var arc = MathF.Sin(dayProgress * MathF.PI);
        var center = new Vector2(
            view.X * (0.08F + 0.84F * dayProgress),
            view.Y * (0.50F - 0.40F * arc));
        var radius = MathF.Min(view.X, view.Y) * 0.035F;
        var horizonFactor = 1.0F - arc;
        var edgeFade = Math.Clamp(MathF.Min(dayProgress, 1.0F - dayProgress) * 20.0F, 0.0F, 1.0F);

        var core = LerpColor(new Color(255, 244, 205, 255),
            new Color(255, 170, 85, 255), horizonFactor * 0.8F);
        var glow = LerpColor(new Color(255, 225, 150, 255),
            new Color(255, 120, 55, 255), horizonFactor * 0.85F);
        var coreAlpha = (int)MathF.Round(core.A * edgeFade);

        renderer.FillCircle(center, radius * 3.0F,
            new Color(glow.R, glow.G, glow.B, (int)MathF.Round(18.0F * edgeFade)), CircleSegments);
        renderer.FillCircle(center, radius * 2.1F,
            new Color(glow.R, glow.G, glow.B, (int)MathF.Round(36.0F * edgeFade)), CircleSegments);
        renderer.FillCircle(center, radius * 1.45F,
            new Color(glow.R, glow.G, glow.B, (int)MathF.Round(65.0F * edgeFade)), CircleSegments);
        renderer.FillCircle(center, radius, new Color(core.R, core.G, core.B, coreAlpha),
            CircleSegments);
    }

    private static void DrawMoon(Renderer2D renderer, Vector2 view, float time, SkySample sky)
    {
        if (sky.NightFactor <= 0.01F)
        {
            return;
        }

        var normalized = NormalizeTime(time);
        float nightProgress;
        if (normalized >= 0.75F)
        {
            nightProgress = (normalized - 0.75F) * 2.0F;
        }
        else if (normalized <= 0.25F)
        {
            nightProgress = (normalized + 0.25F) * 2.0F;
        }
        else
        {
            return;
        }

        var arc = MathF.Sin(nightProgress * MathF.PI);
        var center = new Vector2(
            view.X * (0.08F + 0.84F * nightProgress),
            view.Y * (0.50F - 0.40F * arc));
        var radius = MathF.Min(view.X, view.Y) * 0.028F;
        var visibility = Math.Clamp(sky.NightFactor, 0.0F, 1.0F) *
                         Math.Clamp(MathF.Min(nightProgress, 1.0F - nightProgress) * 20.0F, 0.0F, 1.0F);

        renderer.FillCircle(center, radius * 2.6F,
            new Color(120, 145, 220, (int)(22.0F * visibility)), CircleSegments);
        renderer.FillCircle(center, radius * 1.6F,
            new Color(150, 175, 235, (int)(42.0F * visibility)), CircleSegments);
        renderer.FillCircle(center, radius,
            new Color(228, 236, 250, (int)(255.0F * visibility)), CircleSegments);

        // A couple of darker crater spots make the moon read as a moon rather than a white dot.
        // 两个稍暗的环形山让月亮更像月亮而不是一个白点。
        var craterColor = new Color(185, 198, 225, (int)(180.0F * visibility));
        renderer.FillCircle(center + new Vector2(-radius * 0.28F, -radius * 0.12F),
            radius * 0.22F, craterColor, 16);
        renderer.FillCircle(center + new Vector2(radius * 0.30F, radius * 0.25F),
            radius * 0.15F, craterColor, 16);
    }

    private static SkySample SampleSky(DimensionLightingResource lighting, float time)
    {
        var configured = lighting.SkyGradient;
        IReadOnlyList<SkyGradientKeyframeResource> frames =
            configured is { Count: > 0 } ? configured : DefaultGradient;
        var normalized = NormalizeTime(time);

        SkyGradientKeyframeResource? before = null;
        SkyGradientKeyframeResource? after = null;
        var beforeTime = 0.0F;
        var afterTime = 0.0F;
        foreach (var frame in frames)
        {
            var frameTime = NormalizeTime(frame.Time);
            if (frameTime <= normalized && (before == null || frameTime > beforeTime))
            {
                before = frame;
                beforeTime = frameTime;
            }

            if (frameTime >= normalized && (after == null || frameTime < afterTime))
            {
                after = frame;
                afterTime = frameTime;
            }
        }

        if (before == null)
        {
            before = frames[^1];
            beforeTime = NormalizeTime(before.Time) - 1.0F;
        }

        if (after == null)
        {
            after = frames[0];
            afterTime = NormalizeTime(after.Time) + 1.0F;
        }

        var factor = afterTime <= beforeTime
            ? 0.0F
            : Math.Clamp((normalized - beforeTime) / (afterTime - beforeTime), 0.0F, 1.0F);
        return new SkySample(
            LerpColor(new Color(before.TopR, before.TopG, before.TopB),
                new Color(after.TopR, after.TopG, after.TopB), factor),
            LerpColor(new Color(before.BottomR, before.BottomG, before.BottomB),
                new Color(after.BottomR, after.BottomG, after.BottomB), factor),
            before.NightFactor + (after.NightFactor - before.NightFactor) * factor);
    }

    private static Color LerpColor(Color from, Color to, float factor)
    {
        factor = Math.Clamp(factor, 0.0F, 1.0F);
        return new Color(
            (int)MathF.Round(from.R + (to.R - from.R) * factor),
            (int)MathF.Round(from.G + (to.G - from.G) * factor),
            (int)MathF.Round(from.B + (to.B - from.B) * factor),
            (int)MathF.Round(from.A + (to.A - from.A) * factor));
    }

    private static float NormalizeTime(float time)
    {
        var normalized = time % 1.0F;
        return normalized < 0.0F ? normalized + 1.0F : normalized;
    }

    private static Vector3[] CreateStars()
    {
        var random = new Random(0x51A7);
        var stars = new Vector3[StarCount];
        for (var index = 0; index < stars.Length; index++)
        {
            stars[index] = new Vector3(
                (float)random.NextDouble(),
                (float)random.NextDouble(),
                0.35F + (float)random.NextDouble() * 0.65F);
        }

        return stars;
    }

    private readonly record struct SkySample(Color Top, Color Bottom, float NightFactor);
}
