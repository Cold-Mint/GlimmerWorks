using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items.Abilities;

/// <summary>
/// <para>DecorationAbilityItem</para>
/// <para>装饰能力物品</para>
/// </summary>
/// <remarks>
///<para>These items do not provide any additional abilities; their purpose is solely to serve as decoration for other ability-enhancing items. For example: increasing the flight speed of projectiles.</para>
///<para>这类物品不提供任何额外的能力，它存在的目的只是为其他能力物品提供装饰。例如：增加抛射体的飞行速度。</para>
/// </remarks>
/// <param name="resource"></param>
/// <param name="itemStatus"></param>
public abstract class DecorationAbilityItem(AbilityItemResource resource, ItemStatus itemStatus)
    : AbilityItem(resource, itemStatus)
{
    /// <summary>
    /// <para>Decoration</para>
    /// <para>装饰资源</para>
    /// </summary>
    /// <param name="resource"></param>
    /// <returns>
    ///<para>Returns true if decoration is successful, otherwise returns false</para>
    ///<para>成功装饰返回true，否则返回false</para>
    /// </returns>
    public abstract bool Decoration(Resource resource);

    protected sealed override bool DoUse(AppContext appContext, ItemUseContext context)
    {
        return false;
    }

    protected sealed override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        return false;
    }

    public sealed override bool OnComposedUse(AppContext appContext, ItemUseContext context)
    {
        return false;
    }
}

public abstract class DecorationAbilityItem<T>(T resource, ItemStatus itemStatus)
    : DecorationAbilityItem(resource, itemStatus) where T : AbilityItemResource
{
    protected new T Resource => (T)Definition;

}