using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.Mods.Resources.Projectile;

namespace GlimmerWorks.Engine.Items.Abilities;

public class AbilityDecorationItem(AbilityDecorationResource resource, ItemStatus itemStatus)
    : DecorationAbilityItem<AbilityDecorationResource>(resource, itemStatus)
{
    public override bool Decoration(Resource resource)
    {
        if (resource is not AbilityItemResource abilityItemResource)
        {
            return false;
        }

        var decoration = Resource;
        if (decoration.DurabilityPerUseDelta != 0.0F)
        {
            abilityItemResource.DurabilityPerUse = MathF.Max(0.0F,
                abilityItemResource.DurabilityPerUse + decoration.DurabilityPerUseDelta);
        }

        if (decoration.DurabilityDecayPerTickDelta != 0.0F)
        {
            abilityItemResource.DurabilityDecayPerTick = MathF.Max(0.0F,
                abilityItemResource.DurabilityDecayPerTick +
                decoration.DurabilityDecayPerTickDelta);
        }

        return true;
    }
}