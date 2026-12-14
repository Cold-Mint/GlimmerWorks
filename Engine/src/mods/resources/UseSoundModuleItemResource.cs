using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// Passive ability module that plays a configured sound when the composable item using
/// it succeeds in an action.
/// </para>
/// <para>
/// 被动能力模块，在安装了它的可组合物品成功使用某项操作时播放指定音效。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("use_sound_module")]
public class UseSoundModuleItemResource : AbilityItemResource
{
    /// <summary>
    /// <para>Sound played when the composable item is used successfully.</para>
    /// <para>可组合物品成功使用时播放的音效。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sound")]
    public ResourceRef Sound { get; set; } = new();

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(Sound, selfPackId);
    }
}
