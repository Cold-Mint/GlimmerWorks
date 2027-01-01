using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Shared;
using GlimmerWorks.Shared.Attributes;
using GlimmerWorks.Shared.Resources;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.patch;

[UsedImplicitly]
[DataPackResource("dimension_patch", patch: true)]
public class DimensionResourcePatch : ResourcePatch
{
    [UsedImplicitly]
    [TomlPropertyName("append_biome_list")]
    public List<ResourceRef> AppendBiomeList { get; set; } = [];

    protected override void Patch(DataRepository dataRepository, ResourceRef resourceRef)
    {
        var dimensionResource = dataRepository.Get<DimensionResource>(resourceRef);
        dimensionResource?.BiomeList.AddRange(AppendBiomeList);
    }
}