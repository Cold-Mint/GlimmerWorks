using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>Runtime item base class. It stores the item definition, count and item-specific state.</para>
/// <para>运行时物品基类。保存物品定义、数量和物品自身的状态。</para>
/// </summary>
public abstract class BaseItem(ItemResource definition, ItemStatus itemStatus)
{
    /// <summary>
    /// <para>The item definition this instance was created from.</para>
    /// <para>创建该实例所使用的物品定义。</para>
    /// </summary>
    public ItemResource Definition { get; } = definition;

    /// <summary>
    /// <para>A reference to the item definition, used by saves and cross-pack lookups.</para>
    /// <para>指向物品定义的引用，用于存档和跨包查找。</para>
    /// </summary>
    public ResourceRef DefinitionRef { get; } = new()
    {
        RequesterPackId = definition.PackId,
        TargetPackId = definition.PackId,
        ResourceType = definition.ResourceTypeName,
        ResourceId = definition.ResourceId
    };

    /// <summary>
    /// <para>Item status</para>
    /// <para>物品状态</para>
    /// </summary>
    public ItemStatus ItemStatus { get; } = itemStatus;

    /// <summary>
    /// <para>The number of items in this instance.</para>
    /// <para>该物品实例的数量。</para>
    /// </summary>
    public int Count
    {
        get => ItemStatus.Count;
        set => ItemStatus.Count = value;
    }

    /// <summary>
    /// <para>Whether this item uses the durability system.</para>
    /// <para>该物品是否使用耐久度系统。</para>
    /// </summary>
    public bool HasDurability => Definition.MaxDurability > 0.0F;

    /// <summary>
    /// <para>Maximum durability, or zero when durability is disabled.</para>
    /// <para>最大耐久度；未启用时为零。</para>
    /// </summary>
    public float MaxDurability => MathF.Max(0.0F, Definition.MaxDurability);

    /// <summary>
    /// <para>Current durability. Uninitialized items start at maximum durability.</para>
    /// <para>当前耐久度。尚未初始化的物品从最大耐久度开始。</para>
    /// </summary>
    public float Durability
    {
        get
        {
            if (!HasDurability)
            {
                return 0.0F;
            }

            return System.Math.Clamp(ItemStatus.Durability, 0.0F, MaxDurability);
        }
        set => ItemStatus.Durability = HasDurability
            ? System.Math.Clamp(value, 0.0F, MaxDurability)
            : 0.0F;
    }

    /// <summary>
    /// <para>The global tick when durability was last updated.</para>
    /// <para>上次更新耐久度时的全局 Tick。</para>
    /// </summary>
    public long DurabilityUpdatedTick
    {
        get => ItemStatus.DurabilityUpdatedTick;
        set => ItemStatus.DurabilityUpdatedTick = value;
    }

    /// <summary>
    /// <para>Whether this item has durability and it has reached zero.</para>
    /// <para>该物品是否启用了耐久度且耐久度已归零。</para>
    /// </summary>
    public bool IsDurabilityExhausted => HasDurability && Durability <= 0.0F;

    /// <summary>
    /// <para>Optional player-given name. Empty means the item uses its definition name.</para>
    /// <para>可选的玩家自定义名称。为空时使用物品定义名称。</para>
    /// </summary>
    public string CustomName { get; set; } = string.Empty;

    /// <summary>
    /// <para>Whether this item currently stores other items (for example a composed tool).</para>
    /// <para>该物品当前是否保存了其他物品（例如已装配的工具）。</para>
    /// </summary>
    public virtual bool HasChildItems => false;

    /// <summary>
    /// <para>Get the player-given name when present, otherwise the definition name.</para>
    /// <para>优先返回玩家自定义名称，否则返回物品定义名称。</para>
    /// </summary>
    public string GetDisplayName(AppContext appContext)
    {
        return string.IsNullOrWhiteSpace(CustomName)
            ? Definition.GetDisplayName(appContext)
            : CustomName;
    }

    /// <summary>
    /// <para>Get the material layers owned by this item's definition.</para>
    /// <para>获取该物品定义自身的材质图层。</para>
    /// </summary>
    public virtual IReadOnlyList<MaterialLayer> GetMaterialLayers()
    {
        return Definition.MaterialLayerList;
    }

    /// <summary>
    /// <para>Consume durability and return the amount actually consumed.</para>
    /// <para>消耗耐久度并返回实际消耗量。</para>
    /// </summary>
    /// <param name="amount">
    /// <para>Requested durability amount to consume.</para>
    /// <para>请求消耗的耐久度数量。</para>
    /// </param>
    /// <param name="globalTick">
    /// <para>The global simulation tick when durability is updated.</para>
    /// <para>更新耐久度时的全局模拟 Tick。</para>
    /// </param>
    /// <returns>
    /// <para>The durability amount actually consumed, clamped to the current durability.</para>
    /// <para>实际消耗的耐久度，不会超过当前耐久度。</para>
    /// </returns>
    public float ConsumeDurability(float amount, long globalTick)
    {
        if (!HasDurability || amount <= 0.0F)
        {
            return 0.0F;
        }

        var applied = MathF.Min(Durability, amount);
        Durability -= applied;
        DurabilityUpdatedTick = globalTick;
        return applied;
    }

    /// <summary>
    /// <para>
    /// Apply time-based durability decay up to the given tick. Returns true when the
    /// item is exhausted after this update.
    /// </para>
    /// <para>
    /// 应用截至指定 Tick 的时间耐久损耗。更新后耐久度归零时返回 true。
    /// </para>
    /// </summary>
    public bool ApplyDurabilityDecay(long globalTick)
    {
        if (!HasDurability || Definition.DurabilityDecayPerTick <= 0.0F)
        {
            return false;
        }

        if (Durability <= 0.0F)
        {
            return true;
        }

        if (DurabilityUpdatedTick < 0)
        {
            DurabilityUpdatedTick = globalTick;
            return false;
        }

        if (globalTick <= DurabilityUpdatedTick)
        {
            DurabilityUpdatedTick = globalTick;
            return false;
        }

        var elapsedTicks = globalTick - DurabilityUpdatedTick;
        DurabilityUpdatedTick = globalTick;
        Durability = MathF.Max(0.0F, Durability - elapsedTicks * Definition.DurabilityDecayPerTick);
        return IsDurabilityExhausted;
    }

    /// <summary>
    /// <para>CheckItemStatus</para>
    /// <para>检查物品状态</para>
    /// </summary>
    /// <param name="context">
    /// <para>Runtime item use context.</para>
    /// <para>物品使用的运行时上下文。</para>
    /// </param>
    /// <returns></returns>
    protected bool CheckItemStatus(ItemUseContext context)
    {
        if (ItemStatus.Count <= 0 ||
            (HasDurability && Durability <= 0.0F))
        {
            return false;
        }

        if (!GetFocusedItemActions().HasFlag(context.ItemAction))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// <para>Check the cooling of the items</para>
    /// <para>检查物品的冷却</para>
    /// </summary>
    /// <param name="context"></param>
    /// <returns>
    /// <para>Returning true indicates that it can be used, while returning false indicates that it is unavailable.</para>
    /// <para>返回true表示可使用，返回false表示不可用。</para>
    /// </returns>
    protected bool CheckCooldownTicks(ItemUseContext context)
    {
        var cooldownTicks = GetUseCooldownTicks();
        if (cooldownTicks <= 0)
        {
            return true;
        }

        return context.GlobalTick > ItemStatus.CooldownReadyTick;
    }

    /// <summary>
    /// <para>Cooldown in simulation ticks applied after a successful use.</para>
    /// <para>成功使用后应用的冷却时间（模拟 Tick）。</para>
    /// </summary>
    protected virtual int GetUseCooldownTicks()
    {
        return Definition.CooldownTicks;
    }

    /// <summary>
    /// <para>Consume this item's cooldown after a successful use.</para>
    /// <para>在成功使用后消耗该物品的冷却。</para>
    /// </summary>
    protected void ApplyUseCooldown(ItemUseContext context)
    {
        var cooldownTicks = GetUseCooldownTicks();
        if (cooldownTicks > 0)
        {
            ItemStatus.CooldownReadyTick = context.GlobalTick + cooldownTicks;
        }
    }

    /// <summary>
    /// <para>This item responds to those activities</para>
    /// <para>此物品响应那些活动</para>
    /// </summary>
    /// <returns></returns>
    protected virtual ItemActions GetFocusedItemActions()
    {
        return ItemActions.Main | ItemActions.Secondary;
    }

    /// <summary>
    /// <para>Whether this item responds to the given item action.</para>
    /// <para>该物品是否响应该物品操作。</para>
    /// </summary>
    public bool SupportsItemAction(ItemActions action)
    {
        return GetFocusedItemActions().HasFlag(action);
    }

    /// <summary>
    /// <para>OnUse</para>
    /// <para>当使用时</para>
    /// </summary>
    /// <param name="appContext"></param>
    /// <param name="context">
    /// <para>Runtime item use context.</para>
    /// <para>物品使用的运行时上下文。</para>
    /// </param>
    /// <returns>
    /// <para>如果返回true则表示事件已被处理</para>
    /// </returns>
    public bool OnUse(AppContext appContext, ItemUseContext context)
    {
        if (!CheckItemStatus(context) || !CheckCooldownTicks(context))
        {
            return false;
        }

        if (!DoUse(appContext, context))
        {
            return false;
        }

        ApplyUseCooldown(context);
        ApplyUsingHungerDelta(context);
        ApplyUsingMagicDelta(context);
        if (Definition.Consumable)
        {
            ItemStatus.Count--;
        }

        if (HasDurability)
        {
            ConsumeDurability(Definition.DurabilityPerUse, context.GlobalTick);
        }

        return true;
    }

    /// <summary>
    /// <para>
    /// Get the signed hunger change applied when this item is successfully used.
    /// Positive restores hunger, negative drains it.
    /// </para>
    /// <para>
    /// 获取该物品成功使用时造成的带符号饥饿变化。正数恢复，负数消耗。
    /// </para>
    /// </summary>
    public virtual float GetUsingHungerDelta()
    {
        return Definition.UsingHungerDelta;
    }

    /// <summary>
    /// <para>Get the minimum hunger required to use this item.</para>
    /// <para>获取使用该物品所需的最小饥饿值。</para>
    /// </summary>
    public virtual float GetMinHunger()
    {
        return MathF.Max(0.0F, Definition.MinHunger);
    }

    /// <summary>
    /// <para>Get the minimum magic required to use this item.</para>
    /// <para>获取使用该物品所需的最小法术值。</para>
    /// </summary>
    public virtual float GetMinMagic()
    {
        return MathF.Max(0.0F, Definition.MinMagic);
    }

    /// <summary>
    /// <para>
    /// Get the signed magic change applied when this item is successfully used.
    /// Positive restores magic, negative drains it.
    /// </para>
    /// <para>
    /// 获取该物品成功使用时造成的带符号法术变化。正数恢复，负数消耗。
    /// </para>
    /// </summary>
    public virtual float GetUsingMagicDelta()
    {
        return Definition.UsingMagicDelta;
    }

    /// <summary>
    /// <para>Apply the user's configured item-use hunger delta, if any.</para>
    /// <para>应用使用者配置的物品使用饥饿变化。</para>
    /// </summary>
    protected void ApplyUsingHungerDelta(ItemUseContext context)
    {
        var delta = GetUsingHungerDelta();
        if (delta != 0.0F)
        {
            context.AdjustHunger?.Invoke(delta);
        }
    }

    /// <summary>
    /// <para>Apply the user's configured item-use magic delta, if any.</para>
    /// <para>应用使用者配置的物品使用法术变化。</para>
    /// </summary>
    protected void ApplyUsingMagicDelta(ItemUseContext context)
    {
        var delta = GetUsingMagicDelta();
        if (delta != 0.0F)
        {
            context.AdjustMagic?.Invoke(delta);
        }
    }

    /// <summary>
    /// <para>Use this item as a child of a composable item.</para>
    /// <para>把该物品作为可组合物品的子物品使用。</para>
    /// </summary>
    public virtual bool OnComposedUse(AppContext appContext, ItemUseContext context)
    {
        return OnUse(appContext, context);
    }

    protected virtual bool DoUse(AppContext appContext, ItemUseContext context)
    {
        return false;
    }
}

/// <summary>
/// <para>Runtime item base class with a strongly typed item definition.</para>
/// <para>带强类型物品定义的运行时物品基类。</para>
/// </summary>
public abstract class BaseItem<T>(T resource, ItemStatus itemStatus)
    : BaseItem(resource, itemStatus) where T : ItemResource
{
    /// <summary>
    /// <para>The strongly typed item definition.</para>
    /// <para>强类型的物品定义。</para>
    /// </summary>
    public T ItemResource => (T)Definition;
}