using System.Diagnostics;
using System.Numerics;
using FontStashSharp;
using FontStashSharp.RichText;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Ecs.Debugging;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Widgets;
using JetBrains.Annotations;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using SDL3;
using Label = GlimmerWorks.Game.Widgets.Label;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>DebugPanelSystem</para>
/// <para>F3 开关的调试面板。它负责收集启用的调试选项，并调度选项实现。</para>
/// </summary>
[UsedImplicitly]
public class DebugPanelSystem : GameSystem
{
    private readonly List<Label> _lineLabels = [];
    private readonly List<IDebugOption> _options =
    [
        new FrameRateDebugOption(),
        new PlayerPositionDebugOption(),
        new ChunkBoundsDebugOption(),
        new TerrainBoundsDebugOption(),
        new ChunkLoadingMapDebugOption()
    ];

    private Panel? _overlay;
    private VerticalStackPanel? _linePanel;
    private Label? _footerLabel;
    private int _frameCount;
    private long _lastFrameTimestamp;
    private double _framesPerSecond;

    public override int Order => 1000;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    /// <summary>
    /// <para>The widget that displays the debug panel.</para>
    /// <para>显示调试面板的控件。</para>
    /// </summary>
    public Widget? Overlay => _overlay;

    public override void OnAttach(WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        if (_overlay != null)
        {
            return;
        }

        _overlay = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Stretch,
            Width = 320,
            Visible = false
        };

        _linePanel = new VerticalStackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(16, 16, 0, 0),
            Padding = new Thickness(10, 8),
            Spacing = 4,
            MinWidth = 260,
            Background = new SolidBrush(new FSColor(0, 0, 0, 160))
        };
        _overlay.Widgets.Add(_linePanel);

        _footerLabel = new Label(AppContext.Theme)
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(16, 0, 0, 16),
            Padding = new Thickness(8, 4),
            TextColor = new FSColor(255, 255, 255),
            Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
            TextAlign = TextHorizontalAlignment.Left,
            Background = new SolidBrush(new FSColor(0, 0, 0, 160)),
            Visible = false
        };
        _overlay.Widgets.Add(_footerLabel);
    }

    public override bool Input(SDL.Event sdlEvent)
    {
        if ((SDL.EventType)sdlEvent.Type != SDL.EventType.KeyDown ||
            sdlEvent.Key.Scancode != SDL.Scancode.F3)
        {
            return false;
        }

        var options = AppContext.GameConfig.Debug;
        options.Enabled = !options.Enabled;
        return true;
    }

    public override void OnDraw(Renderer2D renderer)
    {
        UpdateFrameRate();
        if (_overlay == null)
        {
            return;
        }

        var options = AppContext.GameConfig.Debug;
        var snapshot = GameWorld.RenderSnapshot.Current;
        var playerPosition = snapshot.HasPlayer
            ? Vector2.Lerp(snapshot.PlayerPrevious, snapshot.PlayerCurrent, renderer.InterpolationAlpha)
            : (Vector2?)null;
        var context = new DebugDrawContext
        {
            AppContext = AppContext,
            World = World,
            Renderer = renderer,
            PlayerPosition = playerPosition,
            FramesPerSecond = (float)_framesPerSecond
        };

        if (options.Enabled)
        {
            foreach (var option in _options)
            {
                if (option.IsEnabled(options))
                {
                    option.Update(context);
                }
            }
        }

        UpdateLines(context.Lines);

        if (_linePanel != null)
        {
            _linePanel.Visible = context.Lines.Count > 0;
        }

        if (_footerLabel != null)
        {
            _footerLabel.Text = context.FooterText ?? string.Empty;
            _footerLabel.Visible = !string.IsNullOrEmpty(context.FooterText);
        }

        _overlay.Visible = options.Enabled &&
                           (context.Lines.Count > 0 || !string.IsNullOrEmpty(context.FooterText));
    }

    private void UpdateLines(IReadOnlyList<string> lines)
    {
        if (_linePanel == null)
        {
            return;
        }

        while (_lineLabels.Count < lines.Count)
        {
            var label = CreateLine(string.Empty);
            _lineLabels.Add(label);
            _linePanel.Widgets.Add(label);
        }

        while (_lineLabels.Count > lines.Count)
        {
            var label = _lineLabels[^1];
            _lineLabels.RemoveAt(_lineLabels.Count - 1);
            _linePanel.Widgets.Remove(label);
        }

        for (var i = 0; i < lines.Count; i++)
        {
            _lineLabels[i].Text = lines[i];
        }
    }

    private Label CreateLine(string text)
    {
        return new Label(AppContext.Theme)
        {
            Text = text,
            TextColor = new FSColor(255, 255, 255),
            Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
            TextAlign = TextHorizontalAlignment.Left,
            HorizontalAlignment = HorizontalAlignment.Left
        };
    }

    private void UpdateFrameRate()
    {
        var now = Stopwatch.GetTimestamp();
        if (_lastFrameTimestamp == 0)
        {
            _lastFrameTimestamp = now;
            return;
        }

        _frameCount++;
        var elapsed = Stopwatch.GetElapsedTime(_lastFrameTimestamp, now).TotalSeconds;
        if (elapsed < 0.5)
        {
            return;
        }

        _framesPerSecond = _frameCount / elapsed;
        _frameCount = 0;
        _lastFrameTimestamp = now;
    }
}
