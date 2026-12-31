using GlimmerWorks.Core.Mods.Resources.BiomeDecorators;
using JetBrains.Annotations;

namespace GlimmerWorks.Core.Attributes;

/// <summary>
/// <para>For use after reflection by BiomeDecoratorManager</para>
/// <para>供BiomeDecoratorManager反射后使用</para>
/// </summary>
[UsedImplicitly]
[AttributeUsage(AttributeTargets.Class)]
public abstract class BiomeDecoratorAttribute : Attribute
{
    /// <summary>
    /// <para>Get biome decorator resource type</para>
    /// <para>获取生物群系装饰器资源类型</para>
    /// </summary>
    public abstract Type BiomeDecoratorResourceType { get; }
}

/// <summary>
/// <para>This generic type is for use with class annotations</para>
/// <para>此泛型类型供类标注使用</para>
/// </summary>
/// <typeparam name="T"></typeparam>
[UsedImplicitly]
[AttributeUsage(AttributeTargets.Class)]
public class BiomeDecoratorAttribute<T> : BiomeDecoratorAttribute
    where T : BaseBiomeDecoratorResource
{
    public override Type BiomeDecoratorResourceType { get; } = typeof(T);
}