using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Game.Configuration;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Game;

/// <summary>
/// Game configuration, corresponding to the content of config.toml.
/// 游戏配置，对应 config.toml 的内容。
/// </summary>
[UsedImplicitly]
public sealed class GameConfig : EngineConfig
{
    [UsedImplicitly]
    [TomlPropertyName("config_version")]
    public long ConfigVersion { get; set; }

    /// <summary>
    /// UI language code, e.g. "zh_CN". Empty means follow the system.
    /// 界面语言代码，如 "zh_CN"。为空表示跟随系统。
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("language")]
    [Preference(PreferenceEditor.InputText, Group = "General", Order = 10, RestartRequired = true)]
    public string Language { get; set; } = string.Empty;

    [UsedImplicitly]
    [TomlPropertyName("camera_zoom")]
    [Preference(PreferenceEditor.Number, Group = "General", Order = 20,
        Min = 0.5, Max = 4.0, Step = 0.1)]
    public float CameraZoom { get; set; } = 1.0F;

    [UsedImplicitly]
    [TomlPropertyName("links")]
    public List<Link> Links { get; set; } = [];

    /// <summary>
    /// <para>Key bindings for logical game actions.</para>
    /// <para>游戏逻辑动作的按键绑定。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("input")]
    public InputConfig Input { get; set; } = new();

    [UsedImplicitly]
    [TomlPropertyName("window")]
    [Preference(PreferenceEditor.Group, Order = 20)]
    public WindowConfig Window { get; set; } = new();

    [UsedImplicitly]
    [TomlPropertyName("assets_pack_order")]
    public List<string> AssetsPackOrder { get; set; } = [];

    [UsedImplicitly]
    [TomlPropertyName("assets_pack_path")]
    [Preference(PreferenceEditor.InputText, Group = "Paths", Order = 104, RestartRequired = true)]
    public string AssetsPackPath { get; set; } = "mods/assets_pack";

    [UsedImplicitly]
    [TomlPropertyName("debug")]
    [Preference(PreferenceEditor.Group, Order = 200)]
    public DebugConfig Debug { get; set; } = new();

    /// <summary>
    /// <para>Lighting quality and brightness options.</para>
    /// <para>光照质量与亮度选项。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("lighting")]
    [Preference(PreferenceEditor.Group, Order = 250)]
    public LightingConfig Lighting { get; set; } = new();
}

/// <summary>
/// <para>The [lighting] section in config.toml.</para>
/// <para>config.toml 中的 [lighting] 段落。</para>
/// </summary>
[UsedImplicitly]
public sealed class LightingConfig
{
    [UsedImplicitly]
    [TomlPropertyName("enabled")]
    [Preference(PreferenceEditor.Switch, Group = "Lighting", Order = 251)]
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// <para>Minimum ambient light in [0, 1]. Higher values make caves easier to see.</para>
    /// <para>最低环境光，范围 [0, 1]。数值越高洞穴越亮。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("brightness")]
    [Preference(PreferenceEditor.Number, Group = "Lighting", Order = 252,
        Min = 0.0, Max = 0.5, Step = 0.01)]
    public float Brightness { get; set; } = 0.15F;

    /// <summary>
    /// <para>Whether the light map uses bilinear (smooth) or nearest (pixel) sampling.</para>
    /// <para>光照图使用双线性（平滑）还是最近邻（像素）采样。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("smooth")]
    [Preference(PreferenceEditor.Switch, Group = "Lighting", Order = 253)]
    public bool Smooth { get; set; } = true;
}

/// <summary>
/// <para>Debug panel options. The panel itself is toggled with F3.</para>
/// <para>调试面板选项。面板本身通过 F3 开关。</para>
/// </summary>
[UsedImplicitly]
public sealed class DebugConfig
{
    [UsedImplicitly]
    [TomlPropertyName("enabled")]
    [Preference(PreferenceEditor.Switch, Group = "Debug", Order = 209, DisplayName = "Debug Mode")]
    public bool Enabled { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("show_frame_rate")]
    [Preference(PreferenceEditor.Switch, Group = "Debug", Order = 210)]
    public bool ShowFrameRate { get; set; } = true;

    [UsedImplicitly]
    [TomlPropertyName("show_player_position")]
    [Preference(PreferenceEditor.Switch, Group = "Debug", Order = 211)]
    public bool ShowPlayerPosition { get; set; } = true;

    [UsedImplicitly]
    [TomlPropertyName("show_chunk_loading_map")]
    [Preference(PreferenceEditor.Switch, Group = "Debug", Order = 212)]
    public bool ShowChunkLoadingMap { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("show_chunk_bounds")]
    [Preference(PreferenceEditor.Switch, Group = "Debug", Order = 213)]
    public bool ShowChunkBounds { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("show_terrain_bounds")]
    [Preference(PreferenceEditor.Switch, Group = "Debug", Order = 214)]
    public bool ShowTerrainBounds { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("show_collision_boxes")]
    [Preference(PreferenceEditor.Switch, Group = "Debug", Order = 215)]
    public bool ShowCollisionBoxes { get; set; } = true;

    [UsedImplicitly]
    [TomlPropertyName("show_lighting")]
    [Preference(PreferenceEditor.Switch, Group = "Debug", Order = 216)]
    public bool ShowLighting { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("show_melee_range")]
    [Preference(PreferenceEditor.Switch, Group = "Debug", Order = 217)]
    public bool ShowMeleeRange { get; set; }
}

[UsedImplicitly]
public sealed class Link
{
    [UsedImplicitly]
    [TomlPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [UsedImplicitly]
    [TomlPropertyName("title")]
    public string Title { get; set; } = string.Empty;
}

/// <summary>
/// The [window] section in config.toml.
/// config.toml 中的 [window] 段落。
/// </summary>
[UsedImplicitly]
public sealed class WindowConfig
{
    [UsedImplicitly]
    [TomlPropertyName("width")]
    [Preference(PreferenceEditor.Number, Group = "Window", Order = 20,
        Min = 640, Max = 7680, RestartRequired = true)]
    public int Width { get; set; } = 1920;

    [UsedImplicitly]
    [TomlPropertyName("height")]
    [Preference(PreferenceEditor.Number, Group = "Window", Order = 21,
        Min = 360, Max = 4320, RestartRequired = true)]
    public int Height { get; set; } = 1080;

    /// <summary>
    /// Target frame rate. Defaults to 60.
    /// 目标帧率，默认 60。
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("frame_rate")]
    [Preference(PreferenceEditor.Number, Group = "Window", Order = 22,
        Min = 1, Max = 1000)]
    public int FrameRate { get; set; } = 60;

    /// <summary>
    /// Whether vertical sync is enabled.
    /// 是否启用垂直同步。
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("vsync")]
    [Preference(PreferenceEditor.Switch, Group = "Window", Order = 23,
        RestartRequired = true)]
    public bool VSync { get; set; } = true;
}