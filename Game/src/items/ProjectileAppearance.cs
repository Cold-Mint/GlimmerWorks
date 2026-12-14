using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.Graphics;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Resolved visual data for a projectile resource. Size and light come from its material
/// layers instead of separate projectile fields.
/// </para>
/// <para>
/// 抛射体资源解析后的视觉数据。尺寸与光照来自材质图层，而不是独立的抛射体字段。
/// </para>
/// </summary>
public readonly record struct ProjectileAppearance(
    MaterialLayer[] MaterialLayers,
    float Size,
    ResolvedLightEmission Light)
{
    /// <summary>
    /// <para>Resolve material layers, visual size and light for a projectile resource.</para>
    /// <para>解析抛射体资源的材质图层、视觉尺寸与光照。</para>
    /// </summary>
    public static ProjectileAppearance Resolve(GameAppContext appContext,
        ProjectileResource projectile)
    {
        var layers = projectile.MaterialLayerList.ToArray();
        var minX = 0.0F;
        var minY = 0.0F;
        var maxX = 0.0F;
        var maxY = 0.0F;
        var hasBounds = false;
        var bestLight = ResolvedLightEmission.None;

        foreach (var layer in layers)
        {
            var result = appContext.AssetsPackManager.FindAsset<Material>(
                appContext, layer.Material);
            if (!result.Exist || result.Result?.Texture is not { Width: > 0, Height: > 0 } texture)
            {
                continue;
            }

            var left = layer.OffsetPixels.X - texture.Width * 0.5F;
            var right = layer.OffsetPixels.X + texture.Width * 0.5F;
            var bottom = layer.OffsetPixels.Y - texture.Height * 0.5F;
            var top = layer.OffsetPixels.Y + texture.Height * 0.5F;
            if (!hasBounds)
            {
                minX = left;
                maxX = right;
                minY = bottom;
                maxY = top;
                hasBounds = true;
            }
            else
            {
                minX = MathF.Min(minX, left);
                maxX = MathF.Max(maxX, right);
                minY = MathF.Min(minY, bottom);
                maxY = MathF.Max(maxY, top);
            }

            ConsiderLight(result.Result.Light, ref bestLight);
        }

        var size = hasBounds ? MathF.Max(maxX - minX, maxY - minY) : 0.0F;
        return new ProjectileAppearance(layers, size, bestLight);
    }

    private static void ConsiderLight(ResolvedLightEmission candidate,
        ref ResolvedLightEmission best)
    {
        if (!candidate.IsEmitting)
        {
            return;
        }

        if (candidate.Level > best.Level ||
            (candidate.Level == best.Level && candidate.Brightness > best.Brightness))
        {
            best = candidate;
        }
    }
}
