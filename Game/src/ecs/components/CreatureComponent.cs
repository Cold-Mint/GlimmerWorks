using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>
/// Shared runtime state for player and non-player creatures. Creatures are assembled from a
/// tree of rectangular parts. Body parts may expose slots, and slots may equip reusable
/// <see cref="PartResource"/> definitions such as arms or legs.
/// </para>
/// <para>
/// 玩家与非玩家生物共用的运行时状态。生物由一棵矩形部件树组成。身体部件可以提供插槽，
/// 插槽可以装配胳膊、腿等可复用的 <see cref="PartResource"/> 部件。
/// </para>
/// </summary>
public struct CreatureComponent : IComponent
{
    /// <summary>
    /// <para>The data-pack entity definition used to create this creature.</para>
    /// <para>创建该生物所使用的数据包实体定义。</para>
    /// </summary>
    public ResourceRef Definition { get; set; }

    public float MoveSpeed { get; set; }

    public float JumpSpeed { get; set; }

    public float Gravity { get; set; }

    public float MaxFallSpeed { get; set; }

    public Size BodySize { get; set; }

    public Size SpriteSize { get; set; }

    public int SpriteZOrder { get; set; }

    public Color SpriteColor { get; set; }

    public ResourceRef HurtSound { get; set; }

    public ResourceRef DeathSound { get; set; }

    public bool Grounded { get; set; }

    /// <summary>
    /// <para>The assembled part tree. Sharing this reference between component copies is intentional.</para>
    /// <para>装配后的部件树。组件副本之间共享该引用是有意为之。</para>
    /// </summary>
    public CreatureAssembly? Assembly { get; set; }

    /// <summary>
    /// <para>Flattened parts in pre-order. Damage, hit testing and rendering use this array.</para>
    /// <para>按先序遍历展平的部件。伤害、命中检测和渲染使用该数组。</para>
    /// </summary>
    public readonly CreaturePartState[] Parts => Assembly?.PartsArray ?? Array.Empty<CreaturePartState>();

    /// <summary>
    /// <para>Flattened slots owned by all parts.</para>
    /// <para>所有部件持有的插槽的展平数组。</para>
    /// </summary>
    public readonly CreatureSlotState[] Slots => Assembly?.SlotsArray ?? Array.Empty<CreatureSlotState>();

    public readonly float MaxHealth
    {
        get
        {
            var total = 0.0F;
            foreach (var part in Parts)
            {
                total += MathF.Max(0.0F, part.MaxHealth);
            }

            return total;
        }
    }

    public readonly float Health
    {
        get
        {
            var total = 0.0F;
            foreach (var part in Parts)
            {
                total += MathF.Max(0.0F, part.Health);
            }

            return total;
        }
    }

    public readonly bool IsDead
    {
        get
        {
            var parts = Parts;
            if (parts.Length == 0)
            {
                return false;
            }

            var anyAlive = false;
            foreach (var part in parts)
            {
                if (part.Vital && part.Health <= 0.0F)
                {
                    return true;
                }

                if (part.Health > 0.0F)
                {
                    anyAlive = true;
                }
            }

            return !anyAlive;
        }
    }

    /// <summary>
    /// <para>Create a creature component from a data-pack entity definition.</para>
    /// <para>根据数据包实体定义创建生物组件。</para>
    /// </summary>
    public static CreatureComponent From(EntityResource resource, DataRepository dataRepository)
    {
        var bodyWidth = MathF.Max(1.0F, resource.BodySize.X);
        var bodyHeight = MathF.Max(1.0F, resource.BodySize.Y);
        var spriteWidth = resource.SpriteSize.X > 0.0F ? resource.SpriteSize.X : bodyWidth;
        var spriteHeight = resource.SpriteSize.Y > 0.0F ? resource.SpriteSize.Y : bodyHeight;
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
            BodySize = new Size(
                (int)MathF.Round(bodyWidth),
                (int)MathF.Round(bodyHeight)),
            SpriteSize = new Size(
                (int)MathF.Round(spriteWidth),
                (int)MathF.Round(spriteHeight)),
            SpriteZOrder = resource.SpriteZOrder,
            SpriteColor = resource.GetSpriteColor(),
            HurtSound = resource.HurtSound.Clone(),
            DeathSound = resource.DeathSound.Clone(),
            Grounded = false,
            Assembly = CreatureAssembly.From(resource, dataRepository)
        };
    }

    /// <summary>
    /// <para>Find the highest-priority part containing a point relative to the creature center.</para>
    /// <para>查找包含相对生物中心某点的最高优先级部件。</para>
    /// </summary>
    public readonly int FindHitPart(float relativeX, float relativeY)
    {
        var parts = Parts;
        var bestIndex = -1;
        var bestPriority = int.MinValue;
        for (var index = 0; index < parts.Length; index++)
        {
            var part = parts[index];
            if (part.Health <= 0.0F ||
                relativeX < part.WorldOffsetX - part.Width * 0.5F ||
                relativeX > part.WorldOffsetX + part.Width * 0.5F ||
                relativeY < part.WorldOffsetY - part.Height * 0.5F ||
                relativeY > part.WorldOffsetY + part.Height * 0.5F)
            {
                continue;
            }

            if (part.Priority <= bestPriority)
            {
                continue;
            }

            bestIndex = index;
            bestPriority = part.Priority;
        }

        return bestIndex;
    }

    /// <summary>
    /// <para>Apply damage to one part. Returns the damage actually applied.</para>
    /// <para>对指定部件造成伤害，返回实际造成的伤害。</para>
    /// </summary>
    public readonly float TakeDamage(int partIndex, float amount)
    {
        var parts = Parts;
        if (amount <= 0.0F || partIndex < 0 || partIndex >= parts.Length)
        {
            return 0.0F;
        }

        var part = parts[partIndex];
        if (part.Health <= 0.0F)
        {
            return 0.0F;
        }

        var applied = MathF.Min(part.Health, amount);
        part.Health -= applied;
        return applied;
    }

    /// <summary>
    /// <para>Apply damage to the highest-priority living part.</para>
    /// <para>对最高优先级的存活部件造成伤害。</para>
    /// </summary>
    public readonly float TakeDamage(float amount)
    {
        var parts = Parts;
        var bestIndex = -1;
        var bestPriority = int.MinValue;
        for (var index = 0; index < parts.Length; index++)
        {
            var part = parts[index];
            if (part.Health <= 0.0F || part.Priority <= bestPriority)
            {
                continue;
            }

            bestIndex = index;
            bestPriority = part.Priority;
        }

        return bestIndex >= 0 ? TakeDamage(bestIndex, amount) : 0.0F;
    }

    /// <summary>
    /// <para>Restore health across damaged parts. Returns the health actually restored.</para>
    /// <para>在受损部件之间恢复生命值，返回实际恢复量。</para>
    /// </summary>
    public readonly float Heal(float amount)
    {
        if (amount <= 0.0F)
        {
            return 0.0F;
        }

        var remaining = amount;
        var restored = 0.0F;
        foreach (var part in Parts)
        {
            if (remaining <= 0.0F)
            {
                break;
            }

            var missing = MathF.Max(0.0F, part.MaxHealth - part.Health);
            if (missing <= 0.0F)
            {
                continue;
            }

            var applied = MathF.Min(missing, remaining);
            part.Health += applied;
            remaining -= applied;
            restored += applied;
        }

        return restored;
    }

    /// <summary>
    /// <para>Install a part into a slot, validating the slot's accepted tags.</para>
    /// <para>把部件安装到插槽，并校验插槽允许的标签。</para>
    /// </summary>
    public readonly bool TryEquip(string slotId, PartResource partResource, DataRepository dataRepository,
        out string error)
    {
        if (Assembly == null)
        {
            error = "Creature has no assembly.";
            return false;
        }

        return Assembly.TryEquip(slotId, partResource, dataRepository, out error);
    }

    /// <summary>
    /// <para>Load a part resource and install it into a slot.</para>
    /// <para>加载部件资源并安装到插槽。</para>
    /// </summary>
    public readonly bool TryEquip(string slotId, ResourceRef partReference, DataRepository dataRepository,
        out string error)
    {
        var partResource = dataRepository.Get<PartResource>(partReference);
        if (partResource == null)
        {
            error = $"Part '{partReference.ResourceId}' was not found.";
            return false;
        }

        return TryEquip(slotId, partResource, dataRepository, out error);
    }

    /// <summary>
    /// <para>Remove the part installed in a slot together with its children.</para>
    /// <para>移除插槽中已安装的部件及其子部件。</para>
    /// </summary>
    public readonly bool TryUnequip(string slotId, out CreaturePartState? removed)
    {
        if (Assembly == null)
        {
            removed = null;
            return false;
        }

        return Assembly.TryUnequip(slotId, out removed);
    }
}

/// <summary>
/// <para>
/// Runtime part tree. Parts are stored as a flat pre-order array for fast hit testing while
/// keeping parent/child links for assembly changes and offset propagation.
/// </para>
/// <para>
/// 运行时部件树。部件以先序展平数组保存，便于快速命中检测，同时保留父子关系，
/// 以支持装配变更和偏移传递。
/// </para>
/// </summary>
public sealed class CreatureAssembly
{
    private const int MaxDepth = 32;

    private readonly List<CreaturePartState> _roots = [];
    private readonly List<CreaturePartState> _parts = [];
    private readonly List<CreatureSlotState> _slots = [];
    private readonly Dictionary<string, CreaturePartState> _entityPartsById =
        new(StringComparer.OrdinalIgnoreCase);

    private CreatureAssembly()
    {
    }

    public CreaturePartState[] PartsArray { get; private set; } = [];

    public CreatureSlotState[] SlotsArray { get; private set; } = [];

    public static CreatureAssembly From(EntityResource resource, DataRepository dataRepository)
    {
        var assembly = new CreatureAssembly();
        assembly.BuildFromEntity(resource, dataRepository);
        return assembly;
    }

    public bool TryEquip(string slotId, PartResource partResource, DataRepository dataRepository,
        out string error)
    {
        var slot = FindSlot(slotId);
        if (slot == null)
        {
            error = $"Slot '{slotId}' was not found.";
            return false;
        }

        if (slot.Installed != null)
        {
            error = $"Slot '{slotId}' is already occupied.";
            return false;
        }

        if (!slot.AcceptsPart(partResource))
        {
            error = $"Slot '{slotId}' does not accept part '{partResource.ResourceId}'.";
            return false;
        }

        if (GetDepth(slot.Owner) >= MaxDepth)
        {
            error = "Part nesting is too deep.";
            return false;
        }

        var part = CreatePart(partResource);
        AttachToSlot(part, slot);
        ResolveEquippedSlots(dataRepository);
        Rebuild();
        error = string.Empty;
        return true;
    }

    public bool TryUnequip(string slotId, out CreaturePartState? removed)
    {
        var slot = FindSlot(slotId);
        if (slot?.Installed == null)
        {
            removed = null;
            return false;
        }

        removed = slot.Installed;
        Detach(removed);
        Rebuild();
        return true;
    }

    public CreatureSlotState? FindSlot(string slotIdOrPath)
    {
        foreach (var slot in _slots)
        {
            if (string.Equals(slot.Id, slotIdOrPath, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(slot.GetPath(), slotIdOrPath, StringComparison.OrdinalIgnoreCase))
            {
                return slot;
            }
        }

        return null;
    }

    private void BuildFromEntity(EntityResource resource, DataRepository dataRepository)
    {
        if (resource.Parts.Count == 0)
        {
            AddDefaultBody(resource);
        }
        else
        {
            foreach (var definition in resource.Parts)
            {
                if (definition.HasParent)
                {
                    continue;
                }

                var root = CreateEntityPart(definition, resource);
                AddRoot(root);
                _entityPartsById[root.Id] = root;
            }

            // Resolve children in passes so the TOML order of nested parts does not matter.
            // 分多轮解析子部件，使嵌套部件的 TOML 顺序不影响结果。
            var pending = resource.Parts.Where(definition => definition.HasParent).ToList();
            var progress = true;
            while (pending.Count > 0 && progress)
            {
                progress = false;
                for (var index = pending.Count - 1; index >= 0; index--)
                {
                    var definition = pending[index];
                    if (!_entityPartsById.TryGetValue(definition.Parent, out var parent))
                    {
                        continue;
                    }

                    var slot = parent.Slots.FirstOrDefault(candidate =>
                        string.Equals(candidate.Id, definition.Slot, StringComparison.OrdinalIgnoreCase));
                    if (slot == null)
                    {
                        LogCat.Warn(
                            $"[CreatureAssembly] part '{definition.Id}' references missing slot " +
                            $"'{definition.Slot}' on '{parent.Id}'.");
                        pending.RemoveAt(index);
                        progress = true;
                        continue;
                    }

                    if (slot.Installed != null)
                    {
                        LogCat.Warn(
                            $"[CreatureAssembly] slot '{slot.Id}' on '{parent.Id}' is already occupied.");
                        pending.RemoveAt(index);
                        progress = true;
                        continue;
                    }

                    var child = CreateEntityPart(definition, resource);
                    AttachToSlot(child, slot);
                    _entityPartsById[child.Id] = child;
                    pending.RemoveAt(index);
                    progress = true;
                }
            }

            foreach (var definition in pending)
            {
                LogCat.Warn(
                    $"[CreatureAssembly] part '{definition.Id}' references missing parent '{definition.Parent}'.");
            }
        }

        ResolveEquippedSlots(dataRepository);
        Rebuild();
    }

    private void AddDefaultBody(EntityResource resource)
    {
        var width = MathF.Max(1.0F, resource.BodySize.X);
        var height = MathF.Max(1.0F, resource.BodySize.Y);
        var spriteWidth = resource.SpriteSize.X > 0.0F ? resource.SpriteSize.X : width;
        var spriteHeight = resource.SpriteSize.Y > 0.0F ? resource.SpriteSize.Y : height;
        var part = new CreaturePartState
        {
            Id = "body",
            Width = width,
            Height = height,
            MaxHealth = MathF.Max(1.0F, resource.MaxHealth),
            Health = MathF.Max(1.0F, resource.MaxHealth),
            Vital = true,
            Priority = 0,
            Item = new ResourceRef(),
            SpriteSize = new Size(
                (int)MathF.Round(spriteWidth),
                (int)MathF.Round(spriteHeight)),
            SpriteColor = resource.GetSpriteColor(),
            SpriteZOrder = resource.SpriteZOrder
        };
        _parts.Add(part);
        AddRoot(part);
    }

    private CreaturePartState CreateEntityPart(EntityPartResource definition, EntityResource resource)
    {
        var width = MathF.Max(1.0F, definition.Width);
        var height = MathF.Max(1.0F, definition.Height);
        var spriteWidth = definition.SpriteWidth > 0.0F ? definition.SpriteWidth : width;
        var spriteHeight = definition.SpriteHeight > 0.0F ? definition.SpriteHeight : height;
        var entityColor = resource.GetSpriteColor();
        var part = new CreaturePartState
        {
            Id = string.IsNullOrWhiteSpace(definition.Id) ? $"part_{_parts.Count}" : definition.Id,
            Width = width,
            Height = height,
            LocalOffsetX = definition.OffsetX,
            LocalOffsetY = definition.OffsetY,
            MaxHealth = MathF.Max(1.0F, definition.MaxHealth),
            Health = MathF.Max(1.0F, definition.MaxHealth),
            Vital = definition.Vital,
            Priority = definition.Priority,
            Item = definition.Item.Clone(),
            SpriteSize = new Size(
                (int)MathF.Round(spriteWidth),
                (int)MathF.Round(spriteHeight)),
            SpriteColor = string.IsNullOrWhiteSpace(definition.SpriteColor)
                ? entityColor
                : PartResource.ParseColor(definition.SpriteColor, entityColor),
            SpriteZOrder = definition.SpriteZOrder ?? resource.SpriteZOrder,
            Material = definition.Material?.Clone()
        };
        part.Tags.AddRange(definition.Tags);
        _parts.Add(part);
        AddSlots(part, definition.Slots);
        return part;
    }

    private CreaturePartState CreatePart(PartResource resource)
    {
        var width = MathF.Max(1.0F, resource.Width);
        var height = MathF.Max(1.0F, resource.Height);
        var spriteWidth = resource.SpriteWidth > 0.0F ? resource.SpriteWidth : width;
        var spriteHeight = resource.SpriteHeight > 0.0F ? resource.SpriteHeight : height;
        var part = new CreaturePartState
        {
            Id = resource.ResourceId,
            Width = width,
            Height = height,
            LocalOffsetX = resource.OffsetX,
            LocalOffsetY = resource.OffsetY,
            MaxHealth = MathF.Max(1.0F, resource.MaxHealth),
            Health = MathF.Max(1.0F, resource.MaxHealth),
            Vital = resource.Vital,
            Priority = resource.Priority,
            Item = resource.DropItem.Clone(),
            SpriteSize = new Size(
                (int)MathF.Round(spriteWidth),
                (int)MathF.Round(spriteHeight)),
            SpriteColor = resource.GetSpriteColor(),
            SpriteZOrder = resource.SpriteZOrder,
            Material = resource.Material?.Clone(),
            Definition = new ResourceRef
            {
                RequesterPackId = resource.PackId,
                TargetPackId = resource.PackId,
                ResourceType = "part",
                ResourceId = resource.ResourceId
            }
        };
        part.Tags.AddRange(resource.Tags);
        _parts.Add(part);
        AddSlots(part, resource.Slots);
        return part;
    }

    private void AddSlots(CreaturePartState owner, List<PartSlotResource> definitions)
    {
        foreach (var definition in definitions)
        {
            var slot = new CreatureSlotState
            {
                Id = string.IsNullOrWhiteSpace(definition.Id) ? $"slot_{_slots.Count}" : definition.Id,
                Owner = owner,
                Anchor = definition.Anchor,
                OffsetX = definition.OffsetX,
                OffsetY = definition.OffsetY,
                Equipped = definition.Equipped.Clone()
            };
            slot.Accepts.AddRange(definition.Accepts);
            owner.Slots.Add(slot);
            _slots.Add(slot);
        }
    }

    private void ResolveEquippedSlots(DataRepository dataRepository)
    {
        // Slots are appended while resolving, so the index loop also installs nested parts.
        // 解析过程中会追加新插槽，因此索引循环也能继续安装嵌套部件。
        for (var index = 0; index < _slots.Count; index++)
        {
            var slot = _slots[index];
            if (slot.HasResolvedEquipped)
            {
                continue;
            }

            // Default equipment is applied once. Otherwise removing a default part and
            // installing something else would immediately restore the removed part.
            // 默认装备只应用一次；否则拆下默认部件后再安装其他部件时，默认部件会被重新装回去。
            slot.HasResolvedEquipped = true;
            if (slot.Installed != null || !slot.Equipped.IsValid)
            {
                continue;
            }

            if (GetDepth(slot.Owner) >= MaxDepth)
            {
                LogCat.Warn($"[CreatureAssembly] slot '{slot.Id}' exceeded the part nesting limit.");
                continue;
            }

            var partResource = dataRepository.Get<PartResource>(slot.Equipped);
            if (partResource == null)
            {
                continue;
            }

            if (!slot.AcceptsPart(partResource))
            {
                LogCat.Warn(
                    $"[CreatureAssembly] slot '{slot.Id}' does not accept equipped part " +
                    $"'{partResource.PackId}:{partResource.ResourceId}'.");
                continue;
            }

            var part = CreatePart(partResource);
            AttachToSlot(part, slot);
        }
    }

    private void AttachToSlot(CreaturePartState part, CreatureSlotState slot)
    {
        part.Parent = slot.Owner;
        part.InstalledIn = slot;
        slot.Installed = part;
        slot.Owner.Children.Add(part);

        var offset = slot.GetLocalOffset();
        part.LocalOffsetX += offset.X;
        part.LocalOffsetY += offset.Y;
    }

    private void AddRoot(CreaturePartState part)
    {
        part.Parent = null;
        part.InstalledIn = null;
        _roots.Add(part);
    }

    private void Detach(CreaturePartState part)
    {
        if (part.InstalledIn != null)
        {
            part.InstalledIn.Installed = null;
            part.InstalledIn = null;
        }

        part.Parent?.Children.Remove(part);
        part.Parent = null;
        _roots.Remove(part);
        RemoveTree(part);
    }

    private void RemoveTree(CreaturePartState part)
    {
        _parts.Remove(part);
        foreach (var slot in part.Slots)
        {
            _slots.Remove(slot);
        }

        foreach (var child in part.Children.ToArray())
        {
            RemoveTree(child);
        }
    }

    private void Rebuild()
    {
        PartsArray = _parts.ToArray();
        SlotsArray = _slots.ToArray();
        foreach (var root in _roots)
        {
            RecomputeOffsets(root, 0.0F, 0.0F);
        }
    }

    private static void RecomputeOffsets(CreaturePartState part, float parentX, float parentY)
    {
        part.WorldOffsetX = parentX + part.LocalOffsetX;
        part.WorldOffsetY = parentY + part.LocalOffsetY;
        foreach (var child in part.Children)
        {
            RecomputeOffsets(child, part.WorldOffsetX, part.WorldOffsetY);
        }
    }

    private static int GetDepth(CreaturePartState part)
    {
        var depth = 0;
        var current = part.Parent;
        while (current != null && depth < MaxDepth)
        {
            depth++;
            current = current.Parent;
        }

        return depth;
    }
}

/// <summary>
/// <para>Runtime health and hitbox data for one rectangular creature part.</para>
/// <para>一个矩形生物部件的运行时生命值与碰撞盒数据。</para>
/// </summary>
public sealed class CreaturePartState
{
    public string Id { get; set; } = "part";

    /// <summary>
    /// <para>The part resource used to create this part. Empty for inline entity parts.</para>
    /// <para>创建该部件所使用的部件资源。内联在实体中的部件为空。</para>
    /// </summary>
    public ResourceRef Definition { get; set; } = new();

    public CreaturePartState? Parent { get; set; }

    public CreatureSlotState? InstalledIn { get; set; }

    /// <summary>
    /// <para>Offset relative to the parent center (or creature center for roots).</para>
    /// <para>相对父部件中心（根部件则相对生物中心）的偏移。</para>
    /// </summary>
    public float LocalOffsetX { get; set; }

    public float LocalOffsetY { get; set; }

    /// <summary>
    /// <para>Accumulated offset relative to the creature center. Recomputed after assembly changes.</para>
    /// <para>相对生物中心的累积偏移。装配变更后会重新计算。</para>
    /// </summary>
    public float WorldOffsetX { get; set; }

    public float WorldOffsetY { get; set; }

    public float Width { get; set; }

    public float Height { get; set; }

    public float MaxHealth { get; set; }

    public float Health { get; set; }

    public bool Vital { get; set; }

    public int Priority { get; set; }

    public ResourceRef Item { get; set; } = new();

    public Size SpriteSize { get; set; }

    public Color SpriteColor { get; set; }

    public int SpriteZOrder { get; set; }

    public ResourceRef? Material { get; set; }

    public List<string> Tags { get; } = [];

    public List<CreaturePartState> Children { get; } = [];

    public List<CreatureSlotState> Slots { get; } = [];

    public bool IsAlive => Health > 0.0F;

    /// <summary>
    /// <para>Stable path from the creature root, used to address nested slots.</para>
    /// <para>从生物根节点开始的稳定路径，用于定位嵌套插槽。</para>
    /// </summary>
    public string GetPath()
    {
        if (InstalledIn != null)
        {
            return $"{InstalledIn.GetPath()}/{Id}";
        }

        if (Parent != null)
        {
            return $"{Parent.GetPath()}/{Id}";
        }

        return Id;
    }
}

/// <summary>
/// <para>A slot on a runtime part. Slots can be empty or hold an installed part.</para>
/// <para>运行时部件上的插槽。插槽可以为空，也可以持有已安装的部件。</para>
/// </summary>
public sealed class CreatureSlotState
{
    public string Id { get; set; } = "slot";

    public CreaturePartState Owner { get; set; } = null!;

    public string Anchor { get; set; } = "center";

    public float OffsetX { get; set; }

    public float OffsetY { get; set; }

    public List<string> Accepts { get; } = [];

    public ResourceRef Equipped { get; set; } = new();

    public CreaturePartState? Installed { get; set; }

    /// <summary>
    /// <para>Whether the slot's default <see cref="Equipped"/> part has already been considered.</para>
    /// <para>该插槽的默认 <see cref="Equipped"/> 部件是否已经处理过。</para>
    /// </summary>
    public bool HasResolvedEquipped { get; set; }

    /// <summary>
    /// <para>Stable path from the creature root, for example <c>body/leg_left</c>.</para>
    /// <para>从生物根节点开始的稳定路径，例如 <c>body/leg_left</c>。</para>
    /// </summary>
    public string GetPath()
    {
        var ownerPath = Owner.GetPath();
        return string.IsNullOrEmpty(ownerPath) ? Id : $"{ownerPath}/{Id}";
    }

    /// <summary>
    /// <para>Resolve the slot position relative to the owner part center.</para>
    /// <para>计算插槽相对拥有者部件中心的位置。</para>
    /// </summary>
    public Vector2 GetLocalOffset()
    {
        var halfWidth = Owner.Width * 0.5F;
        var halfHeight = Owner.Height * 0.5F;
        var anchorX = 0.0F;
        var anchorY = 0.0F;
        switch (Anchor?.Trim().ToLowerInvariant())
        {
            case "top":
                anchorY = halfHeight;
                break;
            case "bottom":
                anchorY = -halfHeight;
                break;
            case "left":
                anchorX = -halfWidth;
                break;
            case "right":
                anchorX = halfWidth;
                break;
            case "top_left":
                anchorX = -halfWidth;
                anchorY = halfHeight;
                break;
            case "top_right":
                anchorX = halfWidth;
                anchorY = halfHeight;
                break;
            case "bottom_left":
                anchorX = -halfWidth;
                anchorY = -halfHeight;
                break;
            case "bottom_right":
                anchorX = halfWidth;
                anchorY = -halfHeight;
                break;
        }

        return new Vector2(anchorX + OffsetX, anchorY + OffsetY);
    }

    public bool AcceptsPart(PartResource part)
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
                string.Equals(expected, part.ResourceId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            foreach (var tag in part.Tags)
            {
                if (string.Equals(expected, tag?.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
