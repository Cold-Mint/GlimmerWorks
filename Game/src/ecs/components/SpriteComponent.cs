using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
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
    /// <para>
    /// Optional material layer list. When non-empty, every layer is drawn using its own
    /// texture size and offset instead of the single material and size fields.
    /// </para>
    /// <para>
    /// 可选的材质图层列表。非空时按各图层自己的纹理尺寸与偏移绘制，而不是使用单个材质
    /// 和尺寸字段。
    /// </para>
    /// </summary>
    public IReadOnlyList<MaterialLayer>? MaterialLayers { get; set; }

    /// <summary>
    /// <para>Scale applied to material-layer texture sizes and offsets.</para>
    /// <para>应用于材质图层纹理尺寸与偏移的缩放倍率。</para>
    /// </summary>
    public float MaterialScale { get; set; }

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

    /// <summary>
    /// <para>
    /// Counter-clockwise rotation of the sprite material in degrees. Zero means the
    /// texture's top edge points toward world +Y.
    /// </para>
    /// <para>
    /// 精灵材质逆时针旋转角度（度）。为零时纹理上方朝向世界 +Y 方向。
    /// </para>
    /// </summary>
    public float RotationDegrees { get; set; }

    /// <summary>
    /// <para>Length of the fading trail drawn behind this sprite, in pixels. Zero disables it.</para>
    /// <para>绘制在精灵后方的渐隐拖尾长度（像素）。为零表示不绘制。</para>
    /// </summary>
    public float TrailLength { get; set; }

    /// <summary>
    /// <para>RGB color and alpha multiplier of the trail.</para>
    /// <para>拖尾的 RGB 颜色与透明度。</para>
    /// </summary>
    public Color TrailColor { get; set; }
}
