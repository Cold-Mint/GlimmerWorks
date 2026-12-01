using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.Vfs;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods;

/// <summary>
/// <para>Resource</para>
/// <para>资源类</para>
/// </summary>
public class Resource
{
    /// <summary>
    /// <para>Default resource id. It is replaced with the resource name parsed from the file name.</para>
    /// <para>默认资源 ID，会被替换为从文件名解析出的资源名。</para>
    /// </summary>
    public const string ResourceIdPlaceholder = "{_resourceName}";

    [UsedImplicitly]
    [TomlPropertyName("resource_id")]
    public string ResourceId { get; set; } = ResourceIdPlaceholder;

    public string PackId { get; set; } = string.Empty;
    public VirtualPath? VirtualPath { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("display_name")]
    public ResourceRef DisplayName { get; set; } = new();

    public virtual string GetDisplayName(AppContext appContext)
    {
        var stringResources = appContext.DataRepository.Get<StringResource>(DisplayName);
        if (stringResources == null)
        {
            return $"{PackId}:{ResourceId}";
        }

        return stringResources.Value;
    }

    public virtual void BeforeRegister(string selfPackId)
    {
        DisplayName.RequesterPackId = selfPackId;
    }

    public bool Filter(AppContext appContext, string keyString)
    {
        if (ResourceId.Contains(keyString))
        {
            return true;
        }

        if (PackId.Contains(keyString))
        {
            return true;
        }

        if (GetDisplayName(appContext).Contains(keyString))
        {
            return true;
        }

        return false;
    }
}