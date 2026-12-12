using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// The storage of a placed station. It is split into named zones such as input,
/// fuel, output and passive storage while still exposing one flat slot index space
/// for inventory drag-and-drop.
/// </para>
/// <para>
/// 已放置加工站的存储。它被拆分为输入、燃料、输出和普通存储等命名区域，同时仍然
/// 提供一套扁平的槽位索引供物品拖拽使用。
/// </para>
/// </summary>
public class StationStorage : ItemContainer, IItemStore
{
    private readonly StationStorageZone[] _zones;
    private readonly GameAppContext _appContext;
    private int _layoutRevision;

    public StationStorage(StationResource definition,
        IReadOnlyList<StationZoneResource> zones, GameAppContext appContext)
        : base(CalculateSlotCount(zones))
    {
        Definition = definition;
        _appContext = appContext;

        var zoneList = new List<StationStorageZone>(zones.Count);
        var offset = 0;
        foreach (var zone in zones)
        {
            var maxSlots = Math.Max(0, zone.GetMaxSlots());
            if (maxSlots == 0)
            {
                continue;
            }

            var minSlots = Math.Clamp(zone.GetMinSlots(), 1, maxSlots);
            zoneList.Add(new StationStorageZone(zone, offset, minSlots, maxSlots));
            offset += maxSlots;
        }

        _zones = zoneList.ToArray();
    }

    private static int CalculateSlotCount(IReadOnlyList<StationZoneResource> zones)
    {
        var slotCount = 0;
        foreach (var zone in zones)
        {
            slotCount += Math.Max(0, zone.GetMaxSlots());
        }

        return slotCount;
    }

    /// <summary>
    /// <para>The station resource that created this storage.</para>
    /// <para>创建该存储的加工站资源。</para>
    /// </summary>
    public StationResource Definition { get; }

    /// <summary>
    /// <para>The storage zones in display order.</para>
    /// <para>按显示顺序排列的存储区。</para>
    /// </summary>
    public IReadOnlyList<StationStorageZone> Zones => _zones;

    /// <summary>
    /// <para>Increments when the number of visible slots changes, so the UI can rebuild zone grids.</para>
    /// <para>可见槽位数量变化时递增，供界面重建存储区网格。</para>
    /// </summary>
    public int LayoutRevision => Volatile.Read(ref _layoutRevision);

    /// <summary>
    /// <para>Find the zone that owns a flat slot index.</para>
    /// <para>查找某个扁平槽位索引所属的存储区。</para>
    /// </summary>
    public StationStorageZone? FindZone(int slotIndex)
    {
        foreach (var zone in _zones)
        {
            if (slotIndex >= zone.Offset && slotIndex < zone.Offset + zone.SlotCount)
            {
                return zone;
            }
        }

        return null;
    }

    /// <summary>
    /// <para>Whether an item may be inserted into a flat slot index.</para>
    /// <para>某个物品是否可以放入扁平槽位索引。</para>
    /// </summary>
    public override bool CanAccept(int slotIndex, BaseItem? stack)
    {
        var zone = FindZone(slotIndex);
        if (zone == null)
        {
            return false;
        }

        if (stack == null)
        {
            return true;
        }

        return zone.Definition.Accepts(stack.Definition);
    }

    public override bool SetSlot(int index, BaseItem? stack)
    {
        lock (SyncRoot)
        {
            if (!base.SetSlot(index, stack))
            {
                return false;
            }

            ExpandZones();
            return true;
        }
    }

    public override bool SwapSlots(int first, int second)
    {
        lock (SyncRoot)
        {
            if (!base.SwapSlots(first, second))
            {
                return false;
            }

            ExpandZones();
            return true;
        }
    }

    /// <summary>
    /// <para>Restore raw slots and expand zones so every restored stack stays visible.</para>
    /// <para>恢复原始槽位，并扩充存储区，确保所有恢复的物品都保持可见。</para>
    /// </summary>
    public override void RestoreSnapshot(IReadOnlyList<BaseItem?> slots)
    {
        lock (SyncRoot)
        {
            base.RestoreSnapshot(slots);

            var layoutChanged = false;
            foreach (var zone in _zones)
            {
                var highestOccupied = -1;
                for (var offset = 0; offset < zone.Capacity; offset++)
                {
                    var index = zone.Offset + offset;
                    if (index < slots.Count && slots[index] != null)
                    {
                        highestOccupied = offset;
                    }
                }

                var required = Math.Min(zone.Capacity, highestOccupied + 1);
                if (required <= zone.ActiveSlotCount)
                {
                    continue;
                }

                zone.ActiveSlotCount = required;
                layoutChanged = true;
            }

            if (!layoutChanged)
            {
                return;
            }

            Volatile.Write(ref _layoutRevision, _layoutRevision + 1);
            IncrementRevision();
        }
    }

    /// <summary>
    /// <para>Get the stacks that recipes are allowed to read. Input zones are used first.</para>
    /// <para>获取配方可以读取的物品堆叠。优先使用输入区。</para>
    /// </summary>
    public IReadOnlyList<BaseItem> GetRecipeInputStacks()
    {
        lock (SyncRoot)
        {
            return GetStacksCore(GetRecipeInputSlotIndices());
        }
    }

    /// <summary>
    /// <para>Get the stacks of one zone role.</para>
    /// <para>获取某个角色存储区的物品堆叠。</para>
    /// </summary>
    public IReadOnlyList<BaseItem> GetStacks(StationZoneRole role)
    {
        lock (SyncRoot)
        {
            return GetStacksCore(GetSlotIndices(role));
        }
    }

    public override bool TryAddItem(BaseItem stack)
    {
        lock (SyncRoot)
        {
            var indices = GetOutputSlotIndices();
            return TryAddStacksCore([stack], indices);
        }
    }

    /// <summary>
    /// <para>Whether every output of a recipe currently fits into the output area.</para>
    /// <para>配方全部产物当前是否可以放入输出区。</para>
    /// </summary>
    public bool CanFitRecipeOutputs(RecipeResource recipe)
    {
        lock (SyncRoot)
        {
            return CanFitStacksCore(RecipeService.CreateOutputs(_appContext, recipe), GetOutputSlotIndices());
        }
    }

    /// <summary>
    /// <para>Place a recipe's outputs into the output area. Nothing is added when the area is full.</para>
    /// <para>把配方产物放入输出区。输出区已满时不会放入任何物品。</para>
    /// </summary>
    public bool TryAddRecipeOutputs(RecipeResource recipe)
    {
        lock (SyncRoot)
        {
            return TryAddStacksCore(RecipeService.CreateOutputs(_appContext, recipe), GetOutputSlotIndices());
        }
    }

    /// <summary>
    /// <para>Whether the station can consume its recipe inputs, fuel and produce outputs right now.</para>
    /// <para>加工站当前是否可以消耗配方材料、燃料并产出物品。</para>
    /// </summary>
    public bool CanStartOperation(RecipeResource recipe, StationResource station)
    {
        lock (SyncRoot)
        {
            return TryBuildRecipeConsumption(recipe, out _) &&
                   TryBuildFuelConsumption(station, out _) &&
                   CanFitStacksCore(RecipeService.CreateOutputs(_appContext, recipe), GetOutputSlotIndices());
        }
    }

    /// <summary>
    /// <para>Whether the configured fuel zone currently holds enough matching fuel.</para>
    /// <para>配置的燃料区当前是否拥有足够的匹配燃料。</para>
    /// </summary>
    public bool HasFuel(StationResource station)
    {
        lock (SyncRoot)
        {
            return TryBuildFuelConsumption(station, out _);
        }
    }

    /// <summary>
    /// <para>
    /// Consume recipe inputs and one operation's worth of fuel. This is used when a
    /// delayed job is queued, so its materials are reserved before the job starts.
    /// </para>
    /// <para>
    /// 消耗配方材料以及一次操作所需的燃料。延迟任务排队时调用，以便在任务开始前预留材料。
    /// </para>
    /// </summary>
    public bool TryConsumeOperationInputs(RecipeResource recipe, StationResource station)
    {
        lock (SyncRoot)
        {
            if (!TryBuildRecipeConsumption(recipe, out var recipeConsumption) ||
                !TryBuildFuelConsumption(station, out var fuelConsumption))
            {
                return false;
            }

            ApplyConsumption(recipeConsumption);
            ApplyConsumption(fuelConsumption);
            CleanEmptySlots();
            IncrementRevision();
            return true;
        }
    }

    /// <summary>
    /// <para>
    /// Craft an instant recipe, including fuel checks, and place the outputs into the
    /// output area. The operation fails without consuming anything when the output
    /// area cannot hold every output.
    /// </para>
    /// <para>
    /// 制作瞬发配方（包含燃料检查），并把产物放入输出区。输出区无法容纳全部产物时，
    /// 操作失败且不会消耗任何物品。
    /// </para>
    /// </summary>
    public bool TryCraftInstant(RecipeResource recipe, StationResource station)
    {
        lock (SyncRoot)
        {
            var outputs = RecipeService.CreateOutputs(_appContext, recipe);
            if (!TryBuildRecipeConsumption(recipe, out var recipeConsumption) ||
                !TryBuildFuelConsumption(station, out var fuelConsumption) ||
                !CanFitStacksCore(outputs, GetOutputSlotIndices()))
            {
                return false;
            }

            ApplyConsumption(recipeConsumption);
            ApplyConsumption(fuelConsumption);
            if (!TryAddStacksCore(outputs, GetOutputSlotIndices()))
            {
                return false;
            }

            CleanEmptySlots();
            IncrementRevision();
            return true;
        }
    }

    public bool TryConsumeRecipeInputs(GameAppContext appContext, RecipeResource recipe)
    {
        lock (SyncRoot)
        {
            if (!TryBuildRecipeConsumption(recipe, out var consumption))
            {
                return false;
            }

            ApplyConsumption(consumption);
            CleanEmptySlots();
            IncrementRevision();
            return true;
        }
    }

    /// <summary>
    /// <para>Whether two zone layouts are compatible with this storage.</para>
    /// <para>两个存储区布局是否与该存储兼容。</para>
    /// </summary>
    public bool HasSameLayout(IReadOnlyList<StationZoneResource> zones)
    {
        var expected = zones.Where(zone => zone.GetMaxSlots() > 0).ToArray();
        if (expected.Length != _zones.Length)
        {
            return false;
        }

        for (var index = 0; index < expected.Length; index++)
        {
            var current = _zones[index].Definition;
            var next = expected[index];
            if (!string.Equals(current.Id, next.Id, StringComparison.Ordinal) ||
                !string.Equals(current.Role, next.Role, StringComparison.OrdinalIgnoreCase) ||
                current.GetMinSlots() != next.GetMinSlots() ||
                current.GetMaxSlots() != next.GetMaxSlots() ||
                current.GetGrowStep() != next.GetGrowStep() ||
                current.AutoExpand != next.AutoExpand ||
                current.Columns != next.Columns ||
                !HasSameAcceptFilters(current, next))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasSameAcceptFilters(StationZoneResource first, StationZoneResource second)
    {
        if (first.AcceptTags.Count != second.AcceptTags.Count ||
            first.AcceptItems.Count != second.AcceptItems.Count)
        {
            return false;
        }

        for (var index = 0; index < first.AcceptTags.Count; index++)
        {
            if (!string.Equals(first.AcceptTags[index], second.AcceptTags[index],
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        for (var index = 0; index < first.AcceptItems.Count; index++)
        {
            var firstItem = first.AcceptItems[index];
            var secondItem = second.AcceptItems[index];
            if (!string.Equals(firstItem.TargetPackId, secondItem.TargetPackId, StringComparison.Ordinal) ||
                !string.Equals(firstItem.ResourceId, secondItem.ResourceId, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private bool TryBuildRecipeConsumption(RecipeResource recipe,
        out IReadOnlyList<RecipeConsumption> consumption)
    {
        var items = GetStacksCore(GetRecipeInputSlotIndices());
        return RecipeService.TryBuildConsumptionPlan(_appContext, recipe, items, out consumption);
    }

    private bool TryBuildFuelConsumption(StationResource station,
        out IReadOnlyList<RecipeConsumption> consumption)
    {
        var fuelIndices = GetSlotIndices(StationZoneRole.Fuel);
        if (fuelIndices.Count == 0)
        {
            consumption = Array.Empty<RecipeConsumption>();
            return true;
        }

        var required = Math.Max(0, station.FuelCount);
        if (required == 0)
        {
            consumption = Array.Empty<RecipeConsumption>();
            return true;
        }

        var tag = string.IsNullOrWhiteSpace(station.FuelTag) ? "fuel" : station.FuelTag.Trim();
        var result = new List<RecipeConsumption>();
        var remaining = required;
        foreach (var index in fuelIndices)
        {
            var stack = Slots[index];
            if (stack == null || stack.Count <= 0)
            {
                continue;
            }

            if (!stack.Definition.HasTag(tag))
            {
                continue;
            }

            var used = Math.Min(remaining, stack.Count);
            result.Add(new RecipeConsumption(stack, used));
            remaining -= used;
            if (remaining <= 0)
            {
                break;
            }
        }

        consumption = result;
        return remaining <= 0;
    }

    private void ApplyConsumption(IReadOnlyList<RecipeConsumption> consumption)
    {
        foreach (var entry in consumption)
        {
            entry.Stack.Count -= entry.Count;
        }
    }

    private bool CanFitStacksCore(IReadOnlyList<BaseItem> stacks, IReadOnlyList<int> indices)
    {
        if (stacks.Count == 0)
        {
            return true;
        }

        var emptyIndices = new List<int>();
        var mergeKeys = new HashSet<(string PackId, string ResourceId, string CustomName)>();
        foreach (var index in indices)
        {
            var existing = Slots[index];
            if (existing == null)
            {
                emptyIndices.Add(index);
                continue;
            }

            if (!existing.HasChildItems && existing.CapturedCreature == null)
            {
                mergeKeys.Add((existing.DefinitionRef.TargetPackId, existing.DefinitionRef.ResourceId, existing.CustomName));
            }
        }

        var usedEmpty = new HashSet<int>();
        foreach (var stack in stacks)
        {
            if (stack.Count <= 0)
            {
                continue;
            }

            var key = (stack.DefinitionRef.TargetPackId, stack.DefinitionRef.ResourceId, stack.CustomName);
            if (!stack.HasChildItems && stack.CapturedCreature == null && mergeKeys.Contains(key))
            {
                continue;
            }

            var chosen = -1;
            foreach (var index in emptyIndices)
            {
                if (!usedEmpty.Contains(index) && CanAccept(index, stack))
                {
                    chosen = index;
                    break;
                }
            }

            if (chosen < 0)
            {
                return false;
            }

            usedEmpty.Add(chosen);
            if (!stack.HasChildItems && stack.CapturedCreature == null)
            {
                mergeKeys.Add(key);
            }
        }

        return true;
    }

    private bool TryAddStacksCore(IReadOnlyList<BaseItem> stacks, IReadOnlyList<int> indices)
    {
        if (stacks.Count == 0)
        {
            return true;
        }

        if (!CanFitStacksCore(stacks, indices))
        {
            return false;
        }

        var added = false;
        foreach (var stack in stacks)
        {
            if (stack.Count <= 0)
            {
                continue;
            }

            var merged = false;
            if (!stack.HasChildItems && stack.CapturedCreature == null)
            {
                foreach (var index in indices)
                {
                    var existing = Slots[index];
                    if (existing == null || existing.HasChildItems ||
                        existing.CapturedCreature != null ||
                        existing.DefinitionRef.TargetPackId != stack.DefinitionRef.TargetPackId ||
                        existing.DefinitionRef.ResourceId != stack.DefinitionRef.ResourceId ||
                        !string.Equals(existing.CustomName, stack.CustomName, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    existing.Count += stack.Count;
                    merged = true;
                    added = true;
                    break;
                }
            }

            if (merged)
            {
                continue;
            }

            foreach (var index in indices)
            {
                if (Slots[index] != null || !CanAccept(index, stack))
                {
                    continue;
                }

                Slots[index] = stack;
                added = true;
                merged = true;
                break;
            }

            if (!merged)
            {
                return added;
            }
        }

        if (added)
        {
            IncrementRevision();
            ExpandZones();
        }

        return true;
    }

    private List<BaseItem> GetStacksCore(IReadOnlyList<int> indices)
    {
        var result = new List<BaseItem>(indices.Count);
        foreach (var index in indices)
        {
            var stack = Slots[index];
            if (stack != null && stack.Count > 0)
            {
                result.Add(stack);
            }
        }

        return result;
    }

    private IReadOnlyList<int> GetRecipeInputSlotIndices()
    {
        var input = GetSlotIndices(StationZoneRole.Input);
        return input.Count > 0 ? input : GetSlotIndices(StationZoneRole.Storage);
    }

    private IReadOnlyList<int> GetOutputSlotIndices()
    {
        var output = GetSlotIndices(StationZoneRole.Output);
        return output.Count > 0 ? output : GetSlotIndices(StationZoneRole.Storage);
    }

    /// <summary>
    /// <para>Get the flat slot indices belonging to one zone role.</para>
    /// <para>获取某个角色存储区对应的扁平槽位索引。</para>
    /// </summary>
    public List<int> GetSlotIndices(StationZoneRole role)
    {
        var result = new List<int>();
        foreach (var zone in _zones)
        {
            if (zone.Role != role)
            {
                continue;
            }

            for (var offset = 0; offset < zone.SlotCount; offset++)
            {
                result.Add(zone.Offset + offset);
            }
        }

        return result;
    }

    private void CleanEmptySlots()
    {
        for (var index = 0; index < Slots.Length; index++)
        {
            if (Slots[index] is { Count: <= 0 })
            {
                Slots[index] = null;
            }
        }
    }

    private void ExpandZones()
    {
        var layoutChanged = false;
        foreach (var zone in _zones)
        {
            if (!zone.Definition.AutoExpand || zone.ActiveSlotCount >= zone.Capacity)
            {
                continue;
            }

            var allOccupied = true;
            for (var offset = 0; offset < zone.ActiveSlotCount; offset++)
            {
                if (Slots[zone.Offset + offset] != null)
                {
                    continue;
                }

                allOccupied = false;
                break;
            }

            if (!allOccupied)
            {
                continue;
            }

            var next = Math.Min(zone.Capacity,
                zone.ActiveSlotCount + zone.Definition.GetGrowStep());
            if (next == zone.ActiveSlotCount)
            {
                continue;
            }

            zone.ActiveSlotCount = next;
            layoutChanged = true;
        }

        if (!layoutChanged)
        {
            return;
        }

        Volatile.Write(ref _layoutRevision, _layoutRevision + 1);
        IncrementRevision();
    }
}

/// <summary>
/// <para>Runtime information for one zone of a <see cref="StationStorage"/>.</para>
/// <para><see cref="StationStorage"/> 中一个存储区的运行时信息。</para>
/// </summary>
public sealed class StationStorageZone
{
    internal StationStorageZone(StationZoneResource definition, int offset,
        int activeSlotCount, int capacity)
    {
        Definition = definition;
        Offset = offset;
        ActiveSlotCount = activeSlotCount;
        Capacity = capacity;
    }

    public StationZoneResource Definition { get; }

    public int Offset { get; }

    /// <summary>
    /// <para>Number of slots currently visible and usable.</para>
    /// <para>当前可见且可用的槽位数量。</para>
    /// </summary>
    public int ActiveSlotCount { get; internal set; }

    /// <summary>
    /// <para>The maximum number of slots reserved for this zone.</para>
    /// <para>该存储区预留的最大槽位数量。</para>
    /// </summary>
    public int Capacity { get; }

    /// <summary>
    /// <para>Currently visible slot count, used by the UI.</para>
    /// <para>当前可见槽位数量，供界面使用。</para>
    /// </summary>
    public int SlotCount => ActiveSlotCount;

    public string Id => Definition.Id;

    public StationZoneRole Role => Definition.GetRole();

    public int Columns => Math.Max(1, Definition.Columns);

    public bool Accepts(ItemResource item)
    {
        return Definition.Accepts(item);
    }
}
