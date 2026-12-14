using System.Drawing;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics;
using GlimmerWorks.Game.Graphics.Rendering;
using JetBrains.Annotations;
using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.TextureAtlases;
using Myra.Graphics2D.UI;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Shows the player's health, hunger and magic as icon rows in the top-right corner. Each row
/// has ten icons and every icon has five fill stages taken from the shared <c>@core</c> textures.
/// A full row stays visible for a while and is then hidden; it reappears immediately once its
/// value is no longer full.
/// </para>
/// <para>
/// 在右上角以图标行显示玩家的生命值、饥饿度和法术值。每行十个图标，每个图标使用共享
/// <c>@core</c> 纹理中的五档填充状态。数值满的行会短暂停留后隐藏，一旦数值不再满则立即重新显示。
/// </para>
/// </summary>
[UsedImplicitly]
public class VitalHudSystem : GameSystem
{
    private const int IconCount = 10;
    private const int IconSize = 32;
    private const int IconSpacing = 2;
    private const int StageCount = 5;
    private const string TexturePackId = "@core";
    private const long NoTick = -1;
    private const long FullHideDelayTicks = (int)EngineConstant.TicksPerSecond * 3;

    private static readonly Dictionary<string, TextureRegion?> TextureCache = [];
    private static readonly Lock TextureCacheLock = new();

    private readonly Image[] _healthIcons = new Image[IconCount];
    private readonly Image[] _hungerIcons = new Image[IconCount];
    private readonly Image[] _magicIcons = new Image[IconCount];
    private readonly TextureRegion?[] _healthRegions = new TextureRegion?[StageCount];
    private readonly TextureRegion?[] _hungerRegions = new TextureRegion?[StageCount];
    private readonly TextureRegion?[] _magicRegions = new TextureRegion?[StageCount];
    private readonly int[] _healthStages = new int[IconCount];
    private readonly int[] _hungerStages = new int[IconCount];
    private readonly int[] _magicStages = new int[IconCount];

    private VerticalStackPanel? _overlay;
    private HorizontalStackPanel? _healthRow;
    private HorizontalStackPanel? _hungerRow;
    private HorizontalStackPanel? _magicRow;
    private long _healthFullSinceTick = NoTick;
    private long _hungerFullSinceTick = NoTick;
    private long _magicFullSinceTick = NoTick;

    public override int Order => 960;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(PlayerComponent), typeof(CreatureComponent)];

    /// <summary>
    /// <para>The widget that displays the vital icons.</para>
    /// <para>显示生命、饥饿与法术图标的控件。</para>
    /// </summary>
    public Widget? Overlay => _overlay;

    public override void OnAttach(GlimmerWorks.Engine.World.WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        if (_overlay != null)
        {
            return;
        }

        for (var stage = 0; stage < StageCount; stage++)
        {
            _healthRegions[stage] = GetTextureRegion($"health/health_{stage}");
            _hungerRegions[stage] = GetTextureRegion($"hunger/hunger_{stage}");
            _magicRegions[stage] = GetTextureRegion($"magic/magic_{stage}");
        }

        _overlay = new VerticalStackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 16, 16, 0),
            Spacing = 4
        };

        _healthRow = CreateIconRow(_healthIcons, _healthRegions, _healthStages);
        _overlay.Widgets.Add(_healthRow);

        _hungerRow = CreateIconRow(_hungerIcons, _hungerRegions, _hungerStages);
        _overlay.Widgets.Add(_hungerRow);

        _magicRow = CreateIconRow(_magicIcons, _magicRegions, _magicStages);
        _overlay.Widgets.Add(_magicRow);
    }

    public override void OnDraw(Renderer2D renderer)
    {
        if (_overlay == null)
        {
            return;
        }

        var snapshot = GameWorld.RenderSnapshot.Current;
        _overlay.Visible = snapshot.HasPlayer;
        if (!snapshot.HasPlayer)
        {
            _healthFullSinceTick = NoTick;
            _hungerFullSinceTick = NoTick;
            _magicFullSinceTick = NoTick;
            return;
        }

        if (_healthRow != null)
        {
            _healthRow.Visible = UpdateFullHideTimer(ref _healthFullSinceTick, snapshot.Tick,
                snapshot.PlayerHealth, snapshot.PlayerMaxHealth);
        }

        UpdateRow(_healthIcons, _healthRegions, _healthStages,
            snapshot.PlayerHealth, snapshot.PlayerMaxHealth);

        var hungerEnabled = snapshot.PlayerMaxHunger > 0.0F;
        var hungerVisible = UpdateFullHideTimer(ref _hungerFullSinceTick, snapshot.Tick,
            snapshot.PlayerHunger, snapshot.PlayerMaxHunger);
        if (_hungerRow != null)
        {
            _hungerRow.Visible = hungerEnabled && hungerVisible;
        }

        if (hungerEnabled)
        {
            UpdateRow(_hungerIcons, _hungerRegions, _hungerStages,
                snapshot.PlayerHunger, snapshot.PlayerMaxHunger);
        }

        var magicEnabled = snapshot.PlayerMaxMagic > 0.0F;
        var magicVisible = UpdateFullHideTimer(ref _magicFullSinceTick, snapshot.Tick,
            snapshot.PlayerMagic, snapshot.PlayerMaxMagic);
        if (_magicRow != null)
        {
            _magicRow.Visible = magicEnabled && magicVisible;
        }

        if (magicEnabled)
        {
            UpdateRow(_magicIcons, _magicRegions, _magicStages,
                snapshot.PlayerMagic, snapshot.PlayerMaxMagic);
        }
    }

    /// <summary>
    /// <para>
    /// Returns whether the row should be visible. A full row stays visible for
    /// <see cref="FullHideDelayTicks"/> ticks and is then hidden; a non-full row is visible immediately.
    /// </para>
    /// <para>
    /// 返回该行是否应显示。数值满的行会保持显示 <see cref="FullHideDelayTicks"/> 个 Tick 后隐藏；
    /// 数值未满的行则立即显示。
    /// </para>
    /// </summary>
    private static bool UpdateFullHideTimer(ref long fullSinceTick, long currentTick,
        float value, float maximum)
    {
        var isFull = maximum > 0.0F && value >= maximum;
        if (!isFull)
        {
            fullSinceTick = NoTick;
            return true;
        }

        if (fullSinceTick == NoTick)
        {
            fullSinceTick = currentTick;
            return true;
        }

        return currentTick - fullSinceTick < FullHideDelayTicks;
    }

    private static HorizontalStackPanel CreateIconRow(Image[] icons, TextureRegion?[] regions, int[] stages)
    {
        var row = new HorizontalStackPanel
        {
            Spacing = IconSpacing,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        for (var index = 0; index < icons.Length; index++)
        {
            var icon = new Image
            {
                Width = IconSize,
                Height = IconSize,
                ResizeMode = ImageResizeMode.Stretch,
                Renderable = regions[0]
            };
            icons[index] = icon;
            stages[index] = -1;
            row.Widgets.Add(icon);
        }

        return row;
    }

    private static void UpdateRow(Image[] icons, TextureRegion?[] regions, int[] stages,
        float value, float maximum)
    {
        var quarters = maximum > 0.0F
            ? (int)MathF.Round(Math.Clamp(value / maximum, 0.0F, 1.0F) * IconCount * (StageCount - 1))
            : 0;

        for (var index = 0; index < icons.Length; index++)
        {
            var stage = Math.Clamp(quarters - index * (StageCount - 1), 0, StageCount - 1);
            if (stages[index] == stage)
            {
                continue;
            }

            stages[index] = stage;
            icons[index].Renderable = regions[stage];
        }
    }

    private TextureRegion? GetTextureRegion(string resourceId)
    {
        lock (TextureCacheLock)
        {
            if (TextureCache.TryGetValue(resourceId, out var cached))
            {
                return cached;
            }

            var reference = ResourceRef.Create(ResourceType.Texture, TexturePackId, resourceId);
            var texture = AppContext.AssetsPackManager.FindAsset<TextureData>(AppContext, reference).Result;
            TextureRegion? region = null;
            if (texture is { Width: > 0, Height: > 0 })
            {
                var textureManager = MyraEnvironment.Platform.Renderer.TextureManager;
                var uiTexture = textureManager.CreateTexture(texture.Width, texture.Height);
                textureManager.SetTextureData(uiTexture,
                    new Rectangle(0, 0, texture.Width, texture.Height), texture.Pixels);
                region = new TextureRegion(uiTexture);
            }
            else
            {
                LogCat.Warn($"[VitalHud] texture not found: {TexturePackId}:{resourceId}");
            }

            TextureCache[resourceId] = region;
            return region;
        }
    }
}
