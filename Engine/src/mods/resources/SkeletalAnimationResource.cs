using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// Skeletal animation data for a skeleton. A resource contains one or more named clips;
/// each frame animates skeleton slots by offset, scale, color or material.
/// </para>
/// <para>
/// 骨架的骨骼动画数据。一个资源包含一个或多个命名动画片段；每帧通过偏移、缩放、
/// 颜色或材质来驱动骨架插槽。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("skeletal_animation")]
public class SkeletalAnimationResource : Resource
{
    /// <summary>
    /// <para>The clip used when no other clip is selected.</para>
    /// <para>没有选择其他片段时使用的默认动画。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("default_clip")]
    public string DefaultClip { get; set; } = "idle";

    [UsedImplicitly]
    [TomlPropertyName("clips")]
    public List<SkeletalAnimationClipResource> Clips { get; set; } = [];

    public SkeletalAnimationClipResource? FindClip(string? clipId)
    {
        if (!string.IsNullOrWhiteSpace(clipId))
        {
            foreach (var clip in Clips)
            {
                if (string.Equals(clip.Id, clipId.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return clip;
                }
            }
        }

        foreach (var clip in Clips)
        {
            if (string.Equals(clip.Id, DefaultClip.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return clip;
            }
        }

        return Clips.FirstOrDefault();
    }

    public SkeletalAnimationFrameResource? GetFrame(string? clipId, float timeSeconds)
    {
        var clip = FindClip(clipId);
        if (clip == null || clip.Frames.Count == 0)
        {
            return null;
        }

        var frameTime = MathF.Max(0.001F, clip.FrameTime);
        var frameIndex = (int)MathF.Floor(MathF.Max(0.0F, timeSeconds) / frameTime);
        if (clip.Loop)
        {
            frameIndex %= clip.Frames.Count;
        }
        else
        {
            frameIndex = System.Math.Clamp(frameIndex, 0, clip.Frames.Count - 1);
        }

        return clip.Frames[frameIndex];
    }

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var clip in Clips)
        {
            foreach (var frame in clip.Frames)
            {
                foreach (var slot in frame.Slots)
                {
                    if (slot.Material == null)
                    {
                        continue;
                    }

                    if (!string.IsNullOrEmpty(slot.Material.ResourceType) ||
                        !string.IsNullOrEmpty(slot.Material.ResourceId))
                    {
                        slot.Material.RequesterPackId = selfPackId;
                    }
                }
            }
        }
    }
}

[UsedImplicitly]
public class SkeletalAnimationClipResource
{
    [UsedImplicitly]
    [TomlPropertyName("id")]
    public string Id { get; set; } = "idle";

    [UsedImplicitly]
    [TomlPropertyName("loop")]
    public bool Loop { get; set; } = true;

    /// <summary>
    /// <para>Duration of one frame in seconds.</para>
    /// <para>单帧持续时间，单位为秒。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("frame_time")]
    public float FrameTime { get; set; } = 0.12F;

    [UsedImplicitly]
    [TomlPropertyName("frames")]
    public List<SkeletalAnimationFrameResource> Frames { get; set; } = [];
}

[UsedImplicitly]
public class SkeletalAnimationFrameResource
{
    [UsedImplicitly]
    [TomlPropertyName("slots")]
    public List<SkeletalAnimationSlotFrameResource> Slots { get; set; } = [];
}

/// <summary>
/// <para>One animated skeleton slot inside a frame.</para>
/// <para>一帧中一个被驱动的骨架插槽。</para>
/// </summary>
[UsedImplicitly]
public class SkeletalAnimationSlotFrameResource
{
    [UsedImplicitly]
    [TomlPropertyName("slot")]
    public string Slot { get; set; } = string.Empty;

    [UsedImplicitly]
    [TomlPropertyName("offset_x")]
    public float OffsetX { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("offset_y")]
    public float OffsetY { get; set; }

    /// <summary>
    /// <para>Reserved for future renderer support. Currently ignored.</para>
    /// <para>为未来渲染器保留，当前忽略。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("rotation")]
    public float Rotation { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("scale_x")]
    public float ScaleX { get; set; } = 1.0F;

    [UsedImplicitly]
    [TomlPropertyName("scale_y")]
    public float ScaleY { get; set; } = 1.0F;

    /// <summary>
    /// <para>Optional frame color override in hexadecimal form.</para>
    /// <para>可选的帧颜色覆盖，十六进制格式。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sprite_color")]
    public string SpriteColor { get; set; } = string.Empty;

    /// <summary>
    /// <para>Optional frame material override.</para>
    /// <para>可选的帧材质覆盖。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material")]
    public ResourceRef? Material { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("sprite_z_order")]
    public int? SpriteZOrder { get; set; }
}
