using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>A data-pack sound effect. Spatial sounds use a world position when played.</para>
/// <para>数据包音效。空间音效播放时会传入世界坐标。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("sound")]
public class SoundResource : Resource
{
    /// <summary>
    /// <para>The audio asset in an asset pack.</para>
    /// <para>资源包中的音频资产。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("audio")]
    public ResourceRef Audio { get; set; } = new();

    /// <summary>
    /// <para>Base volume multiplier.</para>
    /// <para>基础音量倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("volume")]
    public float Volume { get; set; } = 1.0F;

    /// <summary>
    /// <para>Whether this sound uses 2D world-position panning and distance attenuation.</para>
    /// <para>该音效是否使用二维世界坐标的左右声像和距离衰减。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("spatialized")]
    public bool Spatialized { get; set; } = true;

    /// <summary>
    /// <para>Whether this sound loops forever.</para>
    /// <para>该音效是否无限循环。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("loop")]
    public bool Loop { get; set; }

    /// <summary>
    /// <para>Maximum audible distance in tiles. Spatialized sounds become silent beyond it.</para>
    /// <para>最大可听距离，单位为瓦片。空间音效超过该距离后静音。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_distance")]
    public float MaxDistance { get; set; } = 24.0F;

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        if (!string.IsNullOrEmpty(Audio.ResourceType) || !string.IsNullOrEmpty(Audio.ResourceId))
        {
            Audio.RequesterPackId = selfPackId;
        }
    }
}

/// <summary>
/// <para>A data-pack music track. Music is non-spatial and normally loops.</para>
/// <para>数据包音乐。音乐不做空间定位，通常循环播放。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("music")]
public class MusicResource : Resource
{
    /// <summary>
    /// <para>The audio asset in an asset pack.</para>
    /// <para>资源包中的音频资产。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("audio")]
    public ResourceRef Audio { get; set; } = new();

    /// <summary>
    /// <para>Base volume multiplier.</para>
    /// <para>基础音量倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("volume")]
    public float Volume { get; set; } = 0.6F;

    /// <summary>
    /// <para>Whether this music track loops forever.</para>
    /// <para>该音乐是否无限循环。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("loop")]
    public bool Loop { get; set; } = true;

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        if (!string.IsNullOrEmpty(Audio.ResourceType) || !string.IsNullOrEmpty(Audio.ResourceId))
        {
            Audio.RequesterPackId = selfPackId;
        }
    }
}
