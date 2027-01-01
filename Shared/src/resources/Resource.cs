using System.Reflection;
using GlimmerWorks.Shared.Attributes;
using GlimmerWorks.Shared.Vfs;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Shared.Resources;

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

    public string PackId { get; private set; } = string.Empty;
    public VirtualPath? VirtualPath { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("display_name")]
    public ResourceRef? DisplayName { get; set; }

    public virtual void AfterCreate(string packId)
    {
        PackId = packId;
        DisplayName?.RequesterPackId = packId;
    }

    /// <summary>
    /// <para>Convert to resource reference</para>
    /// <para>转为资源引用</para>
    /// </summary>
    /// <returns></returns>
    public ResourceRef? ToResourceRef()
    {
        var actualType = GetType();
        var dataPackResourceAttribute =
            actualType.GetCustomAttribute<DataPackResourceAttribute>();
        if (dataPackResourceAttribute is not { ExportResourceReferences: true })
        {
            return null;
        }

        return new ResourceRef
        {
            ResourceId = ResourceId,
            TargetPackId = PackId,
            ResourceType = dataPackResourceAttribute.ResourceType
        };
    }
}