using System.Text;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Vfs;
using JetBrains.Annotations;
using Tomlyn.Serialization;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.Mods;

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
    public const string ResourceIdPlaceholder = "{@resourceName}";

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

    /// <summary>
    /// <para>GetUniqueId</para>
    /// <para>获取唯一Id</para>
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public string GetUniqueId<T>() where T : Resource
    {
        var stringBuilder = new StringBuilder();
        stringBuilder.Append(typeof(T).Name);
        stringBuilder.Append(':');
        stringBuilder.Append(PackId);
        stringBuilder.Append(':');
        stringBuilder.Append(ResourceId);
        return stringBuilder.ToString();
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