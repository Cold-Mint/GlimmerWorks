using System.Diagnostics;
using FontStashSharp;
using GlimmerWorks.Visual.Graphics.Rendering;
using GlimmerWorks.Visual.Ui;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Ecs.systems;

/// <summary>
/// <para>
/// Updates the rainbow tooltip labels registered by <see cref="TooltipCreator"/> once per
/// frame. Tooltip widgets are created by Myra outside the ECS, so this system animates their
/// text colors during the render pass.
/// </para>
/// <para>
/// 每帧更新由 <see cref="TooltipCreator"/> 注册的彩虹 Tooltip 标签。Tooltip 控件由 Myra
/// 在 ECS 之外创建，因此该系统在渲染阶段驱动它们的文字颜色动画。
/// </para>
/// </summary>
[UsedImplicitly]
public class RainbowTooltipSystem : GameSystem
{
    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();

    public override int Order => 1100;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public override void OnDraw(Renderer2D renderer)
    {
        var labels = TooltipCreator.RainbowLabels;
        if (labels.Count == 0)
        {
            return;
        }

        var time = (float)_stopwatch.Elapsed.TotalSeconds;
        for (var index = 0; index < labels.Count; index++)
        {
            var hue = (time * 0.2F + index * 0.11F) % 1.0F;
            labels[index].TextColor = HsvToColor(hue, 0.82F, 1.0F);
        }
    }

    private static FSColor HsvToColor(float hue, float saturation, float value)
    {
        var h = (hue - MathF.Floor(hue)) * 6.0F;
        var sector = (int)MathF.Floor(h);
        var fraction = h - sector;
        var p = value * (1.0F - saturation);
        var q = value * (1.0F - saturation * fraction);
        var t = value * (1.0F - saturation * (1.0F - fraction));

        var (r, g, b) = sector switch
        {
            0 => (value, t, p),
            1 => (q, value, p),
            2 => (p, value, t),
            3 => (p, q, value),
            4 => (t, p, value),
            _ => (value, p, q)
        };

        return new FSColor(
            (int)MathF.Round(r * 255.0F),
            (int)MathF.Round(g * 255.0F),
            (int)MathF.Round(b * 255.0F));
    }
}
