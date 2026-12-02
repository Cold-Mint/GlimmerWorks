using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>SpriteComponent</para>
/// <para>一个世界空间的精灵。没有材质时渲染系统会使用纯色矩形占位。</para>
/// </summary>
public struct SpriteComponent : IComponent
{
    /// <summary>
    /// <para>The material used for this sprite. Optional.</para>
    /// <para>精灵使用的材质，可选。</para>
    /// </summary>
    public ResourceRef? Material { get; set; }

    /// <summary>
    /// <para>The sprite size in pixels.</para>
    /// <para>精灵尺寸（像素）。</para>
    /// </summary>
    public Size Size { get; set; }

    /// <summary>
    /// <para>Tint applied to the sprite.</para>
    /// <para>精灵的染色。</para>
    /// </summary>
    public Color Tint { get; set; }

    /// <summary>
    /// <para>Draw order. Smaller values are drawn first.</para>
    /// <para>绘制顺序，数值越小越先绘制。</para>
    /// </summary>
    public int ZOrder { get; set; }
}
