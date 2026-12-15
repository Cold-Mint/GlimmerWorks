using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Items.Abilities;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.World;
using AppContext = GlimmerWorks.Engine.AppContext;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// A runtime meleeAbility. It damages every creature whose body overlaps an offset
/// rectangle in front of the user.
/// </para>
/// <para>
/// 近战能力运行时实现。对使用者前方偏移矩形范围内的所有生物造成伤害。
/// </para>
/// </summary>
public class MeleeAbilityItem(MeleeAbilityItemResource resource, ItemStatus itemStatus)
    : AbilityItem<MeleeAbilityItemResource>(resource, itemStatus)
{
    protected override ItemActions GetFocusedItemActions()
    {
        return ItemActions.Main;
    }


    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        return MeleeAttackService.TryAttack(
            (GameWorldContext)context.World,
            context,
            Resource.Damage,
            Resource.DamageType,
            new System.Numerics.Vector2(Resource.HitboxSize.X, Resource.HitboxSize.Y),
            new System.Numerics.Vector2(Resource.HitboxOffset.X, Resource.HitboxOffset.Y),
            Resource.RotateToCursor,
            Resource.FriendlyFire);
    }
}