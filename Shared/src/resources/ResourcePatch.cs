using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Shared.Resources;

/// <summary>
/// <para>IResourcePatch</para>
/// <para>资源补丁</para>
/// </summary>
public abstract class ResourcePatch
{
    [UsedImplicitly]
    [TomlPropertyName("target_list")]
    public List<ResourceRef> TargetList { get; set; } = [];

    /// <summary>
    /// <para>Apply patch</para>
    /// <para>应用补丁</para>
    /// </summary>
    /// <param name="dataRepository"></param>
    public void ApplyPatch(DataRepository dataRepository)
    {
        foreach (var resourceRef in TargetList)
        {
            Patch(dataRepository, resourceRef);
        }
    }

    protected abstract void Patch(DataRepository dataRepository, ResourceRef resourceRef);
}