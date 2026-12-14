using GlimmerWorks.Engine.Mods.Resources;
using AppContext = GlimmerWorks.Engine.AppContext;

namespace GlimmerWorks.Engine.Mods;

/// <summary>
/// <para>
/// Helpers for turning data-pack tag ids into localized display text.
/// </para>
/// <para>
/// 把数据包标签 ID 转换为本地化显示文本的辅助方法。
/// </para>
/// </summary>
public static class TagLocalizationExtensions
{
    /// <summary>
    /// <para>
    /// Resolve the localized display name for a tag. Falls back to the raw tag when no
    /// <see cref="TagStringResource"/> is defined.
    /// </para>
    /// <para>
    /// 获取标签的本地化显示名称。没有对应 <see cref="TagStringResource"/> 时回退到原始标签。
    /// </para>
    /// </summary>
    public static string GetTagDisplayName(this AppContext appContext, string? tag)
    {
        var expected = tag?.Trim();
        if (string.IsNullOrEmpty(expected))
        {
            return string.Empty;
        }

        // Later packs are loaded after built-in packs, so last match acts as an override.
        // 用户包在内置包之后加载，因此取最后一个匹配项作为覆盖。
        var resource = appContext.DataRepository
            .GetResourceList<TagStringResource>()
            .LastOrDefault(candidate =>
                string.Equals(candidate.ResourceId, expected, StringComparison.OrdinalIgnoreCase));

        return string.IsNullOrWhiteSpace(resource?.Value) ? expected : resource.Value;
    }
}
