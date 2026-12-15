using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>
/// Runtime state for the player and non-player creatures. Health and collision are one
/// rectangle; visual details are provided by an optional skeleton with material slots.
/// </para>
/// <para>
/// 玩家与非玩家生物的运行时状态。生命和碰撞都是一个矩形；视觉细节由可选的骨架和
/// 材质插槽提供。
/// </para>
/// </summary>
public struct CreatureComponent : IComponent
{
    public ResourceRef Definition { get; set; }

    public float MoveSpeed { get; set; }

    public float JumpSpeed { get; set; }

    public float Gravity { get; set; }

    public float MaxFallSpeed { get; set; }

    /// <summary>
    /// <para>
    /// Multiplier applied to landing fall damage. Zero makes the creature immune to fall
    /// damage, 1.0 takes normal damage, and 2.0 takes double damage.
    /// </para>
    /// <para>
    /// 坠落伤害倍率。为零表示该生物不受坠落伤害，1.0 为正常伤害，2.0 为双倍伤害。
    /// </para>
    /// </summary>
    public float FallDamageMultiplier { get; set; }

    /// <summary>
    /// <para>Damage category applied by time-of-day damage.</para>
    /// <para>时间段伤害造成的伤害类型。</para>
    /// </summary>
    public DamageType TimeDamageType { get; set; }

    /// <summary>
    /// <para>Health lost per second while inside the configured time-damage window.</para>
    /// <para>位于配置的时间段伤害窗口内时每秒损失的生命值。</para>
    /// </summary>
    public float TimeDamagePerSecond { get; set; }

    /// <summary>
    /// <para>Start of the time-damage window, normalized to [0, 1].</para>
    /// <para>时间段伤害窗口起点，归一化到 [0, 1]。</para>
    /// </summary>
    public float TimeDamageStartTime { get; set; }

    /// <summary>
    /// <para>End of the time-damage window, normalized to [0, 1].</para>
    /// <para>时间段伤害窗口终点，归一化到 [0, 1]。</para>
    /// </summary>
    public float TimeDamageEndTime { get; set; }

    public Size BodySize { get; set; }

    public Size SpriteSize { get; set; }

    public int SpriteZOrder { get; set; }

    public Color SpriteColor { get; set; }

    public ResourceRef Material { get; set; }

    public ResourceRef HurtSound { get; set; }

    public ResourceRef DeathSound { get; set; }

    /// <summary>
    /// <para>Loot table rolled when this creature dies.</para>
    /// <para>该生物死亡时使用的战利品表。</para>
    /// </summary>
    public ResourceRef LootTable { get; set; }

    /// <summary>
    /// <para>
    /// Factions this creature belongs to. The same creature may belong to several factions.
    /// </para>
    /// <para>
    /// 该生物所属的阵营。同一个生物可以属于多个阵营。
    /// </para>
    /// </summary>
    public ResourceRef[] Factions { get; set; }

    /// <summary>
    /// <para>
    /// Item used when this creature has no held item, or when the held item does not handle
    /// the use action.
    /// </para>
    /// <para>
    /// 生物没有手持物品，或手持物品未处理本次使用时采用的物品。
    /// </para>
    /// </summary>
    public ResourceRef EmptyUseItem { get; set; }

    public bool Grounded { get; set; }

    /// <summary>
    /// <para>Remaining seconds of the white hit flash effect.</para>
    /// <para>白色受击闪烁剩余时间（秒）。</para>
    /// </summary>
    public float HitFlashSeconds { get; set; }

    public float MaxHealth { get; set; }

    public float Health { get; set; }

    /// <summary>
    /// <para>Maximum hunger. Zero disables hunger for this creature.</para>
    /// <para>最大饥饿度。为零表示该生物不启用饥饿。</para>
    /// </summary>
    public float MaxHunger { get; set; }

    /// <summary>
    /// <para>Current hunger. Reaching zero causes starvation damage.</para>
    /// <para>当前饥饿度。降至零后开始受到饥饿伤害。</para>
    /// </summary>
    public float Hunger { get; set; }

    /// <summary>
    /// <para>Hunger points lost per second while moving.</para>
    /// <para>移动时每秒损失的饥饿度。</para>
    /// </summary>
    public float HungerDrainPerSecond { get; set; }

    /// <summary>
    /// <para>Health lost per second while hunger is zero.</para>
    /// <para>饥饿度为零时每秒损失的生命值。</para>
    /// </summary>
    public float StarvationDamagePerSecond { get; set; }

    /// <summary>
    /// <para>Maximum magic. Zero disables magic for this creature.</para>
    /// <para>最大法术值。为零表示该生物不启用法术。</para>
    /// </summary>
    public float MaxMagic { get; set; }

    /// <summary>
    /// <para>Current magic. Magic regenerates automatically over time.</para>
    /// <para>当前法术值。法术值会随时间自动恢复。</para>
    /// </summary>
    public float Magic { get; set; }

    /// <summary>
    /// <para>Magic restored per second.</para>
    /// <para>每秒恢复的法术值。</para>
    /// </summary>
    public float MagicRegenPerSecond { get; set; }

    /// <summary>
    /// <para>The skeleton used to draw this creature, or empty for a single rectangle.</para>
    /// <para>用于绘制该生物的骨架；为空时使用单个矩形。</para>
    /// </summary>
    public ResourceRef Skeleton { get; set; }

    /// <summary>
    /// <para>The skeletal animation resource used by this creature.</para>
    /// <para>该生物使用的骨骼动画资源。</para>
    /// </summary>
    public ResourceRef SkeletalAnimation { get; set; }

    public CreatureSkeleton? SkeletonRig { get; set; }

    public string AnimationClip { get; set; }

    public float AnimationTime { get; set; }

    public readonly CreatureSkeletonSlotState[] Slots =>
        SkeletonRig?.Slots ?? [];

    public readonly bool IsDead => Health <= 0.0F;

    public static CreatureComponent From(EntityResource resource, DataRepository dataRepository)
    {
        var bodyWidth = MathF.Max(1.0F, resource.BodySize.X);
        var bodyHeight = MathF.Max(1.0F, resource.BodySize.Y);
        var spriteWidth = resource.SpriteSize.X > 0.0F ? resource.SpriteSize.X : bodyWidth;
        var spriteHeight = resource.SpriteSize.Y > 0.0F ? resource.SpriteSize.Y : bodyHeight;
        var skeletonResource = resource.Skeleton.IsValid
            ? dataRepository.Get<SkeletonResource>(resource.Skeleton)
            : null;
        var animationResource = resource.SkeletalAnimation.IsValid
            ? dataRepository.Get<SkeletalAnimationResource>(resource.SkeletalAnimation)
            : null;
        var timeDamage = resource.TimeDamage ?? new CreatureTimeDamageResource();

        return new CreatureComponent
        {
            Definition = new ResourceRef
            {
                RequesterPackId = resource.PackId,
                TargetPackId = resource.PackId,
                ResourceType = "entity",
                ResourceId = resource.ResourceId
            },
            MoveSpeed = resource.MoveSpeed,
            JumpSpeed = resource.JumpSpeed,
            Gravity = resource.Gravity,
            MaxFallSpeed = resource.MaxFallSpeed,
            FallDamageMultiplier = MathF.Max(0.0F, resource.FallDamageMultiplier),
            TimeDamageType = timeDamage.DamageType,
            TimeDamagePerSecond = MathF.Max(0.0F, timeDamage.DamagePerSecond),
            TimeDamageStartTime = Math.Clamp(timeDamage.StartTime, 0.0F, 1.0F),
            TimeDamageEndTime = Math.Clamp(timeDamage.EndTime, 0.0F, 1.0F),
            BodySize = new Size(
                (int)MathF.Round(bodyWidth),
                (int)MathF.Round(bodyHeight)),
            SpriteSize = new Size(
                (int)MathF.Round(spriteWidth),
                (int)MathF.Round(spriteHeight)),
            SpriteZOrder = resource.SpriteZOrder,
            SpriteColor = resource.GetSpriteColor(),
            Material = new ResourceRef(),
            HurtSound = resource.HurtSound.Clone(),
            DeathSound = resource.DeathSound.Clone(),
            LootTable = resource.LootTable.Clone(),
            Factions = resource.Factions.Select(static faction => faction.Clone()).ToArray(),
            EmptyUseItem = resource.EmptyUseItem.Clone(),
            Grounded = false,
            MaxHealth = MathF.Max(0.0F, resource.MaxHealth),
            Health = MathF.Max(0.0F, resource.MaxHealth),
            MaxHunger = MathF.Max(0.0F, resource.MaxHunger),
            Hunger = MathF.Max(0.0F, resource.MaxHunger),
            HungerDrainPerSecond = MathF.Max(0.0F, resource.HungerDrainPerSecond),
            StarvationDamagePerSecond = MathF.Max(0.0F, resource.StarvationDamagePerSecond),
            MaxMagic = MathF.Max(0.0F, resource.MaxMagic),
            Magic = MathF.Max(0.0F, resource.MaxMagic),
            MagicRegenPerSecond = MathF.Max(0.0F, resource.MagicRegenPerSecond),
            Skeleton = resource.Skeleton.Clone(),
            SkeletalAnimation = resource.SkeletalAnimation.Clone(),
            SkeletonRig = skeletonResource == null
                ? null
                : CreatureSkeleton.From(skeletonResource, resource),
            AnimationClip = animationResource?.DefaultClip ?? string.Empty
        };
    }

    /// <summary>
    /// <para>Whether a point relative to the creature center is inside the body rectangle.</para>
    /// <para>相对生物中心的某个点是否位于身体矩形内。</para>
    /// </summary>
    public readonly bool ContainsPoint(float relativeX, float relativeY)
    {
        return MathF.Abs(relativeX) <= BodySize.X * 0.5F &&
               MathF.Abs(relativeY) <= BodySize.Y * 0.5F;
    }

    /// <summary>
    /// <para>
    /// Apply a signed health change to the whole creature. Positive values deal damage,
    /// negative values restore health, and the non-negative amount actually applied is returned.
    /// </para>
    /// <para>
    /// 对整个生物应用带符号的生命值变化。正数造成伤害，负数恢复生命值，返回实际生效的非负数量。
    /// </para>
    /// </summary>
    public float TakeDamage(float damage, DamageType damageType)
    {
        if (damage >= 0.0F)
        {
            var appliedDamage = MathF.Min(Health, damage);
            Health -= appliedDamage;
            if (appliedDamage > 0.0F)
            {
                HitFlashSeconds = 0.12F;
            }

            return appliedDamage;
        }

        var maxHealth = MathF.Max(0.0F, MaxHealth);
        var appliedHealing = MathF.Min(MathF.Max(0.0F, maxHealth - Health), -damage);
        Health += appliedHealing;
        return appliedHealing;
    }

    /// <summary>
    /// <para>Restore hunger and return the amount actually restored.</para>
    /// <para>恢复饥饿度并返回实际恢复的量。</para>
    /// </summary>
    public float Feed(float amount)
    {
        var maxHunger = MathF.Max(0.0F, MaxHunger);
        var applied = MathF.Min(MathF.Max(0.0F, maxHunger - Hunger), MathF.Max(0.0F, amount));
        Hunger += applied;
        return applied;
    }

    /// <summary>
    /// <para>Drain hunger and return the amount actually drained.</para>
    /// <para>消耗饥饿度并返回实际消耗的量。</para>
    /// </summary>
    public float DrainHunger(float amount)
    {
        var applied = MathF.Min(MathF.Max(0.0F, Hunger), MathF.Max(0.0F, amount));
        Hunger -= applied;
        return applied;
    }

    /// <summary>
    /// <para>Restore magic and return the amount actually restored.</para>
    /// <para>恢复法术值并返回实际恢复的量。</para>
    /// </summary>
    public float RestoreMagic(float amount)
    {
        var maxMagic = MathF.Max(0.0F, MaxMagic);
        var applied = MathF.Min(MathF.Max(0.0F, maxMagic - Magic), MathF.Max(0.0F, amount));
        Magic += applied;
        return applied;
    }

    /// <summary>
    /// <para>Drain magic and return the amount actually drained.</para>
    /// <para>消耗法术值并返回实际消耗的量。</para>
    /// </summary>
    public float DrainMagic(float amount)
    {
        var applied = MathF.Min(MathF.Max(0.0F, Magic), MathF.Max(0.0F, amount));
        Magic -= applied;
        return applied;
    }

    public CreatureSkeletonSlotState? FindSlot(string slotId)
    {
        foreach (var slot in Slots)
        {
            if (string.Equals(slot.Id, slotId, StringComparison.OrdinalIgnoreCase))
            {
                return slot;
            }
        }

        return null;
    }

    /// <summary>
    /// <para>Place a material into a skeleton slot, replacing any previous override.</para>
    /// <para>把材质放入骨架插槽，替换之前的覆盖材质。</para>
    /// </summary>
    public bool TrySetSlotMaterial(string slotId, ResourceRef material)
    {
        var slot = FindSlot(slotId);
        if (slot == null || !slot.AcceptsMaterial(material))
        {
            return false;
        }

        slot.OverrideMaterial = material.Clone();
        return true;
    }

    public bool ClearSlotMaterial(string slotId)
    {
        var slot = FindSlot(slotId);
        if (slot == null)
        {
            return false;
        }

        slot.OverrideMaterial = null;
        return true;
    }
}

/// <summary>
/// <para>Runtime skeleton state built from a <see cref="SkeletonResource"/>.</para>
/// <para>由 <see cref="SkeletonResource"/> 构建的运行时骨架状态。</para>
/// </summary>
public sealed class CreatureSkeleton
{
    public float OffsetX { get; init; }

    public float OffsetY { get; init; }

    public CreatureSkeletonSlotState[] Slots { get; init; } = [];

    public static CreatureSkeleton From(SkeletonResource resource, EntityResource entity)
    {
        var defaultColor = entity.GetSpriteColor();
        var defaultWidth = entity.SpriteSize.X > 0.0F ? entity.SpriteSize.X : entity.BodySize.X;
        var defaultHeight = entity.SpriteSize.Y > 0.0F ? entity.SpriteSize.Y : entity.BodySize.Y;
        var slots = new CreatureSkeletonSlotState[resource.Slots.Count];
        for (var index = 0; index < resource.Slots.Count; index++)
        {
            var definition = resource.Slots[index];
            var width = definition.SpriteWidth > 0.0F ? definition.SpriteWidth : defaultWidth;
            var height = definition.SpriteHeight > 0.0F ? definition.SpriteHeight : defaultHeight;
            var slot = new CreatureSkeletonSlotState
            {
                Id = definition.Id,
                OffsetX = definition.OffsetX,
                OffsetY = definition.OffsetY,
                SpriteWidth = MathF.Max(1.0F, width),
                SpriteHeight = MathF.Max(1.0F, height),
                SpriteColor = string.IsNullOrWhiteSpace(definition.SpriteColor)
                    ? defaultColor
                    : ColorParser.Parse(definition.SpriteColor, defaultColor),
                SpriteZOrder = definition.SpriteZOrder,
                Material = definition.Material.Clone()
            };
            slot.Accepts.AddRange(definition.Accepts);
            slots[index] = slot;
        }

        return new CreatureSkeleton
        {
            OffsetX = resource.OffsetX,
            OffsetY = resource.OffsetY,
            Slots = slots
        };
    }
}

/// <summary>
/// <para>Runtime state for one skeleton draw slot.</para>
/// <para>一个骨架绘制插槽的运行时状态。</para>
/// </summary>
public sealed class CreatureSkeletonSlotState
{
    public string Id { get; init; } = "slot";

    public float OffsetX { get; init; }

    public float OffsetY { get; init; }

    public float SpriteWidth { get; init; }

    public float SpriteHeight { get; init; }

    public Color SpriteColor { get; init; }

    public int SpriteZOrder { get; init; }

    public ResourceRef Material { get; init; } = new();

    public ResourceRef? OverrideMaterial { get; set; }

    public List<string> Accepts { get; } = [];

    public ResourceRef? GetMaterial()
    {
        if (OverrideMaterial is { IsValid: true })
        {
            return OverrideMaterial;
        }

        return Material.IsValid ? Material : null;
    }

    public bool AcceptsMaterial(ResourceRef material)
    {
        if (Accepts.Count == 0)
        {
            return true;
        }

        foreach (var accepted in Accepts)
        {
            var expected = accepted?.Trim();
            if (string.IsNullOrEmpty(expected))
            {
                continue;
            }

            if (expected == "*" ||
                string.Equals(expected, material.ResourceId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
