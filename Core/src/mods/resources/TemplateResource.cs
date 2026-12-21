using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Mods;
using JetBrains.Annotations;

namespace GlimmerWorks.Core.Mods.Resources;

/// <summary>
/// <para>TemplateResource</para>
/// <para>模板资源</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("template", autoDeserialization: false)]
public class TemplateResource : Resource
{
    public string Content { get; init; } = string.Empty;
}