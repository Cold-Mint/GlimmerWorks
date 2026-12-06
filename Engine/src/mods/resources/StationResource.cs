using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>A data-pack crafting station. It selects which recipe group the station can use.</para>
/// <para>数据包加工站。它决定该加工站使用哪个配方组。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("station")]
public class StationResource : Resource
{
    /// <summary>
    /// <para>The recipe group shown by this station.</para>
    /// <para>该加工站显示的配方组。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("recipe_group")]
    public string RecipeGroup { get; set; } = string.Empty;
}
