using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Game.Graphics;

/// <summary>
/// <para>Resolves inline and reusable light definitions into runtime values.</para>
/// <para>把内联与可复用的光照定义解析为运行时值。</para>
/// </summary>
public static class LightDefinitionResolver
{
    /// <summary>
    /// <para>
    /// Resolve a light reference or inline definition. A valid <paramref name="reference"/>
    /// always wins; otherwise the inline definition is used.
    /// </para>
    /// <para>
    /// 解析光照引用或内联定义。有效的 <paramref name="reference"/> 优先，否则使用内联定义。
    /// </para>
    /// </summary>
    public static ResolvedLightEmission Resolve(GameAppContext appContext,
        LightEmissionDefinition? inline, ResourceRef? reference, string requesterPackId, string owner)
    {
        if (reference != null && !string.IsNullOrWhiteSpace(reference.ResourceId))
        {
            reference.RequesterPackId = requesterPackId;
            if (string.IsNullOrWhiteSpace(reference.ResourceType))
            {
                reference.ResourceType = ResourceType.Light;
            }

            var result = appContext.AssetsPackManager.FindAsset<LightEmissionDefinition>(appContext, reference);
            if (result.Exist && result.Result != null)
            {
                return result.Result.Resolve();
            }

            LogCat.Warn(
                $"{owner}: light_ref '{reference.TargetPackId}:{reference.ResourceId}' was not found.");
            return ResolvedLightEmission.None;
        }

        return inline is { IsEmitting: true }
            ? inline.Resolve()
            : ResolvedLightEmission.None;
    }

    /// <summary>
    /// <para>Resolve a light reference without an inline fallback.</para>
    /// <para>解析光照引用，不使用内联回退。</para>
    /// </summary>
    public static ResolvedLightEmission Resolve(GameAppContext appContext, ResourceRef? reference,
        string requesterPackId, string owner)
    {
        return Resolve(appContext, null, reference, requesterPackId, owner);
    }
}
