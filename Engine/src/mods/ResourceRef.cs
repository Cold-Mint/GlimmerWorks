using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods;

public class ResourceRef
{
    public static readonly string CoreDataPackId = "@core";

    public string RequesterPackId { get; set; } = string.Empty;

    [UsedImplicitly]
    [TomlPropertyName("target_pack_id")]
    public string TargetPackId { get; set; } = string.Empty;

    [UsedImplicitly]
    [TomlPropertyName("resource_id")]
    public string ResourceId { get; set; } = string.Empty;

    [UsedImplicitly]
    [TomlPropertyName("resource_type")]
    public string ResourceType { get; set; } = string.Empty;

    /// <summary>
    /// <para>IsValid</para>
    ///<para>是否合法</para>
    /// </summary>
    public bool IsValid => !string.IsNullOrEmpty(RequesterPackId) && !string.IsNullOrEmpty(ResourceId) &&
                           !string.IsNullOrEmpty(ResourceType);

    /// <summary>
    /// <para>Clone this reference.</para>
    /// <para>复制当前资源引用。</para>
    /// </summary>
    /// <returns></returns>
    public ResourceRef Clone()
    {
        return new ResourceRef
        {
            RequesterPackId = RequesterPackId,
            TargetPackId = TargetPackId,
            ResourceId = ResourceId,
            ResourceType = ResourceType
        };
    }

    /// <summary>
    /// <para>FromString</para>
    /// <para>从字符串表示的形式中构建资源引用</para>
    /// </summary>
    /// <param name="shot">
    ///<para>Resource Type: Target Pack ID: Resource ID</para>
    ///<para>格式：ResourceType:TargetPackId:ResourceId </para>
    /// </param>
    /// <param name="requesterPackId"></param>
    /// <returns></returns>
    public static ResourceRef? FromString(string shot, string requesterPackId)
    {
        var array = shot.Split(':');
        if (array.Length < 3)
        {
            return null;
        }

        return new ResourceRef
        {
            RequesterPackId = requesterPackId,
            ResourceType = array[0],
            TargetPackId = array[1],
            ResourceId = array[2]
        };
    }

    /// <summary>
    /// <para>Create</para>
    /// <para>创建资源引用</para>
    /// </summary>
    /// <param name="resourceType"></param>
    /// <param name="targetPackId">
    ///<para>The pack that owns the resource.</para>
    ///<para>资源所在的资产包 ID。</para>
    /// </param>
    /// <param name="resourceId"></param>
    /// <returns></returns>
    public static ResourceRef Create(string resourceType,
        string targetPackId,
        string resourceId)
    {
        return new ResourceRef
        {
            RequesterPackId = CoreDataPackId,
            ResourceType = resourceType,
            TargetPackId = targetPackId,
            ResourceId = resourceId
        };
    }
}