using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// Base definition of a projectile fired by ranged abilities. Projectile modules applied
/// to the same composable item modify these values when a shot is composed.
/// </para>
/// <para>
/// 远程能力发射的抛射体基础定义。同一可组合物品中的抛射体模块会在组合射击时修改
/// 这些数值。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("projectile")]
public class ProjectileResource : Resource
{
    /// <summary>
    /// <para>Projectile speed in pixels per second.</para>
    /// <para>抛射体速度，单位为像素/秒。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_speed")]
    public float ProjectileSpeed { get; set; } = 800.0F;

    /// <summary>
    /// <para>Maximum projectile travel distance in tiles.</para>
    /// <para>抛射体最大飞行距离，单位为瓦片。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("range")]
    public float Range { get; set; } = 12.0F;

    /// <summary>
    /// <para>Whether this projectile can damage creatures on the shooter's side.</para>
    /// <para>该抛射体是否可以伤害射手同阵营的生物。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("friendly_fire")]
    public bool FriendlyFire { get; set; } = true;

    /// <summary>
    /// <para>
    /// Material layers used to draw this projectile, in draw order. Layer textures define
    /// the projectile size, color and light emission.
    /// </para>
    /// <para>
    /// 用于绘制该抛射体的材质图层，按绘制顺序排列。图层纹理决定抛射体的尺寸、颜色与光照。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material_layers")]
    public List<MaterialLayer> MaterialLayerList { get; set; } = [];

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var layer in MaterialLayerList)
        {
            if (!string.IsNullOrEmpty(layer.Material.ResourceType) ||
                !string.IsNullOrEmpty(layer.Material.ResourceId))
            {
                layer.Material.RequesterPackId = selfPackId;
            }
        }
    }
}
