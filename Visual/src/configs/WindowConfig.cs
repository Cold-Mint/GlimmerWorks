using JetBrains.Annotations;
using SDL3;
using Tomlyn.Serialization;

namespace GlimmerWorks.Visual.Configs;

public class WindowConfig
{
    /// <summary>
    /// <para>Width</para>
    /// <para>宽度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("width")]
    public int Width { get; set; } = 800;

    /// <summary>
    /// <para>Height</para>
    /// <para>高度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("height")]
    public int Height { get; set; } = 600;

    /// <summary>
    /// <para>FrameRate</para>
    /// <para>屏幕刷新率</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("frame_rate")]
    public int FrameRate { get; set; } = 60;
    
    /// <summary>
    /// <para>VSync</para>
    /// <para>垂直同步</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("vsync")]
    public bool VSync { get; set; }
}