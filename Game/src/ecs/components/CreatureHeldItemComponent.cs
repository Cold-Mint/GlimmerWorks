using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Items;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>
/// A runtime item held by an AI creature. The item can be any item resource, so the same
/// component supports guns, melee weapons, magic items and tools without special cases.
/// </para>
/// <para>
/// AI 生物持有的运行时物品。物品可以是任意物品资源，因此同一组件无需特殊分支即可支持
/// 枪械、近战武器、魔法物品和工具。
/// </para>
/// </summary>
public struct CreatureHeldItemComponent : IComponent
{
    public BaseItem? Item { get; set; }

    public AbilityCooldownService? Cooldowns { get; set; }

    public ItemActions Action { get; set; }

    public static CreatureHeldItemComponent? TryCreate(GameAppContext appContext,
        EntityResource resource)
    {
        if (!resource.HeldItem.IsValid)
        {
            return null;
        }

        var item = ItemFactory.Create(appContext, resource.HeldItem);
        if (item == null)
        {
            LogCat.Warn(
                $"[CreatureHeldItem] item not found: " +
                $"{resource.HeldItem.TargetPackId}:{resource.HeldItem.ResourceType}:" +
                $"{resource.HeldItem.ResourceId}");
            return null;
        }

        var action = string.Equals(resource.HeldItemAction?.Trim(), "secondary",
            StringComparison.OrdinalIgnoreCase)
            ? ItemActions.Secondary
            : ItemActions.Main;

        return new CreatureHeldItemComponent
        {
            Item = item,
            Cooldowns = new AbilityCooldownService(),
            Action = action
        };
    }
}
