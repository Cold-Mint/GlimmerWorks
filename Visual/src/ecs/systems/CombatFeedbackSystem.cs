using System.Diagnostics;
using System.Numerics;
using FontStashSharp;
using GlimmerWorks.Core;
using GlimmerWorks.Visual.Feedback;
using GlimmerWorks.Visual.Graphics.Rendering;
using GlimmerWorks.Visual.Ui.Theme;
using GlimmerWorks.Visual.Widgets;
using JetBrains.Annotations;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;
using Label = Myra.Graphics2D.UI.Label;

namespace GlimmerWorks.Visual.Ecs.systems;

/// <summary>
/// <para>
/// Drives floating combat damage numbers and screen shake. Damage producers enqueue
/// events; this system creates and animates Myra labels during the render pass.
/// </para>
/// <para>
/// 驱动浮动战斗伤害数字与屏幕震动。伤害产生方把事件入队，本系统在渲染阶段创建并驱动
/// Myra 文本控件。
/// </para>
/// </summary>
[UsedImplicitly]
public class CombatFeedbackSystem : GameSystem
{
    private const double DamageNumberLifetimeSeconds = 0.85;
    private const float DamageNumberRisePixels = 38.0F;

    private sealed class DamageNumber
    {
        public required Label Label { get; init; }
        public required Vector2 WorldPosition { get; init; }
        public required long CreatedTimestamp { get; init; }
        public required DamageType DamageType { get; init; }
        public required bool IsHeal { get; init; }
    }

    private readonly List<DamageNumber> _numbers = [];
    private PassthroughPanel? _overlay;

    public override int Order => 940;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    /// <summary>
    /// <para>The widget that hosts floating damage labels.</para>
    /// <para>承载浮动伤害文本的控件。</para>
    /// </summary>
    public Widget? Overlay => _overlay;

    public override void OnAttach(GlimmerWorks.Core.World.WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        if (_overlay != null)
        {
            return;
        }

        _overlay = new PassthroughPanel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
        if (deltaSeconds > 0.0F)
        {
            GameWorld.ScreenShake.Decay(deltaSeconds);
        }

        while (CombatFeedbackService.TryDequeueShake(out var strength))
        {
            GameWorld.ScreenShake.Add(strength);
        }
    }

    public override void OnDraw(Renderer2D renderer)
    {
        if (_overlay == null)
        {
            return;
        }

        var now = Stopwatch.GetTimestamp();
        while (CombatFeedbackService.TryDequeueDamage(out var feedback))
        {
            CreateNumber(feedback, now);
        }

        for (var index = _numbers.Count - 1; index >= 0; index--)
        {
            var number = _numbers[index];
            var age = Stopwatch.GetElapsedTime(number.CreatedTimestamp, now).TotalSeconds;
            if (age >= DamageNumberLifetimeSeconds)
            {
                _overlay.Widgets.Remove(number.Label);
                _numbers.RemoveAt(index);
                continue;
            }

            var screen = renderer.WorldToScreen(new WorldRect(
                number.WorldPosition.X, number.WorldPosition.Y, 0.0F, 0.0F));
            var progress = (float)(age / DamageNumberLifetimeSeconds);
            var (red, green, blue) = GetColor(number.DamageType, number.IsHeal);
            var alpha = (byte)Math.Clamp((int)MathF.Round(255.0F * (1.0F - progress)), 0, 255);
            number.Label.Left = (int)MathF.Round(screen.Left - 18.0F);
            number.Label.Top = (int)MathF.Round(screen.Top - 14.0F - progress *
                DamageNumberRisePixels);
            number.Label.TextColor = new FSColor(red, green, blue, alpha);
        }

        _overlay.Visible = _numbers.Count > 0;
    }

    private void CreateNumber(DamageFeedbackEvent feedback, long timestamp)
    {
        var isHeal = feedback.Amount < 0.0F || feedback.Kind == DamageFeedbackKind.Heal;
        var label = new Label
        {
            Text = isHeal
                ? $"{MathF.Abs(feedback.Amount):0}"
                : feedback.Kind == DamageFeedbackKind.Normal
                    ? $"{feedback.Amount:0}"
                    : $"-{feedback.Amount:0}",
            Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
            MinHeight = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };

        var (red, green, blue) = GetColor(feedback.DamageType, isHeal);
        label.TextColor = new FSColor(red, green, blue, 255);
        _overlay!.Widgets.Add(label);
        _numbers.Add(new DamageNumber
        {
            Label = label,
            WorldPosition = feedback.WorldPosition,
            CreatedTimestamp = timestamp,
            DamageType = feedback.DamageType,
            IsHeal = isHeal
        });
    }

    private static (int Red, int Green, int Blue) GetColor(DamageType damageType, bool isHeal)
    {
        if (isHeal)
        {
            return (96, 255, 128);
        }

        return damageType switch
        {
            DamageType.Magical => (96, 160, 255),
            _ => (255, 88, 88)
        };
    }
}
