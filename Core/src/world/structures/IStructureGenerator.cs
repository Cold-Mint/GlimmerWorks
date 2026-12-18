using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Structures;

/// <summary>
/// <para>Builds a structure from a data-pack structure definition.</para>
/// <para>根据数据包中的结构定义生成结构。</para>
/// </summary>
public interface IStructureGenerator
{
    /// <summary>
    /// <para>Generate a structure at the given world origin.</para>
    /// <para>在指定世界原点生成结构。</para>
    /// </summary>
    /// <param name="context">
    ///<para>Read-only generation context.</para>
    ///<para>只读生成上下文。</para>
    /// </param>
    /// <param name="origin">
    ///<para>The world tile chosen by the placement conditions.</para>
    ///<para>由放置条件确认的世界瓦片原点。</para>
    /// </param>
    /// <param name="definition">
    ///<para>The structure resource definition.</para>
    ///<para>结构资源定义。</para>
    /// </param>
    /// <returns>
    ///<para>The generated structure, or <c>null</c> when the configuration is invalid.</para>
    ///<para>生成的结构；配置无效时返回 <c>null</c>。</para>
    /// </returns>
    Structure? Generate(StructureGenerationContext context, TileVector origin, StructureResource definition);
}
