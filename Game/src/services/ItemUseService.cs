using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Shared item-use path for the player and AI creatures. It checks hunger/magic costs,
/// builds a <see cref="ItemUseContext"/> for any user entity, and routes the action through
/// the normal item implementation.
/// </para>
/// <para>
/// 玩家与 AI 生物共用的物品使用路径。它会检查饥饿/法术消耗，为任意使用者实体构建
/// <see cref="ItemUseContext"/>，并通过普通物品实现执行操作。
/// </para>
/// </summary>
public static class ItemUseService
{
    /// <summary>
    /// <para>Whether a user can pay the item's minimum and per-use resource costs.</para>
    /// <para>使用者是否能够支付物品的最低值与每次使用消耗。</para>
    /// </summary>
    public static bool CanUse(WorldContext world, Entity? user, BaseItem item)
    {
        var minHunger = item.GetMinHunger();
        var minMagic = item.GetMinMagic();
        var magicCost = MathF.Max(0.0F, -item.GetUsingMagicDelta());
        if (minHunger <= 0.0F && minMagic <= 0.0F && magicCost <= 0.0F)
        {
            return true;
        }

        if (user is not { } userEntity ||
            !world.EntityManager.TryGetComponent<CreatureComponent>(userEntity, out var creature))
        {
            return false;
        }

        if (creature.Hunger < minHunger)
        {
            LogCat.Debug(
                $"[ItemUse] not enough hunger item={item.Definition.ResourceId} " +
                $"required={minHunger:F1} hunger={creature.Hunger:F1}");
            return false;
        }

        if (creature.Magic < minMagic)
        {
            LogCat.Debug(
                $"[ItemUse] not enough magic (minimum) item={item.Definition.ResourceId} " +
                $"required={minMagic:F1} magic={creature.Magic:F1}");
            return false;
        }

        if (creature.Magic < magicCost)
        {
            LogCat.Debug(
                $"[ItemUse] not enough magic (cost) item={item.Definition.ResourceId} " +
                $"cost={magicCost:F1} magic={creature.Magic:F1}");
            return false;
        }

        return true;
    }

    /// <summary>
    /// <para>Use an item for any creature entity.</para>
    /// <para>让任意生物实体使用一个物品。</para>
    /// </summary>
    public static bool TryUse(WorldContext world, Entity? user, BaseItem item,
        TileVector targetTile, BodyCollider userCollider, float deltaSeconds, long globalTick,
        ItemActions action, float useRangeTiles = 8.0F,
        TileRotation placementRotation = TileRotation.Deg0)
    {
        if (!CanUse(world, user, item))
        {
            return false;
        }

        var context = new ItemUseContext
        {
            World = world,
            User = user,
            TargetTile = targetTile,
            UserCollider = userCollider,
            ItemAction = action,
            UseRangeTiles = useRangeTiles,
            DeltaSeconds = deltaSeconds,
            GlobalTick = globalTick,
            PlacementRotation = placementRotation,
            AdjustHunger = delta => AdjustHunger(world, user, delta),
            AdjustMagic = delta => AdjustMagic(world, user, delta),
            PlaySound2D = sound =>
            {
                if (world is GameWorldContext gameWorld)
                {
                    gameWorld.Audio.PlaySound2D(sound);
                }
            },
        };

        return item.OnUse(world.AppContext, context);
    }

    private static float AdjustHunger(WorldContext world, Entity? user, float delta)
    {
        if (user is not { } userEntity ||
            !world.EntityManager.TryGetComponent<CreatureComponent>(userEntity, out var creature))
        {
            return 0.0F;
        }

        var applied = delta >= 0.0F
            ? creature.Feed(delta)
            : -creature.DrainHunger(-delta);
        if (applied != 0.0F)
        {
            world.EntityManager.SetComponent(userEntity, creature);
        }

        return applied;
    }

    private static float AdjustMagic(WorldContext world, Entity? user, float delta)
    {
        if (user is not { } userEntity ||
            !world.EntityManager.TryGetComponent<CreatureComponent>(userEntity, out var creature))
        {
            return 0.0F;
        }

        var applied = delta >= 0.0F
            ? creature.RestoreMagic(delta)
            : -creature.DrainMagic(-delta);
        if (applied != 0.0F)
        {
            world.EntityManager.SetComponent(userEntity, creature);
        }

        return applied;
    }
}
