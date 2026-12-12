using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// A data-pack crafting station. A station exposes a recipe group and one or more
/// storage zones; the zones decide which items are used as recipe inputs, fuel and
/// outputs.
/// </para>
/// <para>
/// 数据包加工站。加工站提供一个配方组以及一个或多个存储区；存储区决定哪些物品
/// 用作配方输入、燃料和输出。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("station")]
public class StationResource : Resource
{
    /// <summary>
    /// <para>
    /// Station UI kind. Use <c>crafting</c> for normal recipe/storage stations,
    /// <c>creature_editor</c> for the creature part editor, <c>refactor</c> for the
    /// composable-item refactor table and <c>name_editor</c> for the item naming station.
    /// </para>
    /// <para>
    /// 站台界面类型。普通配方/存储站台使用 <c>crafting</c>，生物部件编辑站台使用
    /// <c>creature_editor</c>，可组合物品重构台使用 <c>refactor</c>，物品命名台使用
    /// <c>name_editor</c>。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("ui")]
    public string Ui { get; set; } = "crafting";

    /// <summary>
    /// <para>Whether this station opens the creature part editor.</para>
    /// <para>该站台是否打开生物部件编辑器。</para>
    /// </summary>
    public bool IsCreatureEditor =>
        string.Equals(Ui?.Trim(), "creature_editor", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// <para>Whether this station opens the composable-item refactor table.</para>
    /// <para>该站台是否打开可组合物品重构台。</para>
    /// </summary>
    public bool IsRefactor =>
        string.Equals(Ui?.Trim(), "refactor", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// <para>Whether this station opens the item naming editor.</para>
    /// <para>该站台是否打开物品命名编辑器。</para>
    /// </summary>
    public bool IsNameEditor =>
        string.Equals(Ui?.Trim(), "name_editor", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// <para>Whether this station uses the normal crafting/storage UI.</para>
    /// <para>该站台是否使用普通的配方/存储界面。</para>
    /// </summary>
    public bool IsCrafting => !IsCreatureEditor && !IsRefactor && !IsNameEditor;

    /// <summary>
    /// <para>The recipe group shown by this station.</para>
    /// <para>该加工站显示的配方组。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("recipe_group")]
    public string RecipeGroup { get; set; } = string.Empty;

    /// <summary>
    /// <para>
    /// Optional action label shown on the craft button, such as "Smelt" for a furnace.
    /// When empty, the UI uses the default craft label.
    /// </para>
    /// <para>
    /// 可选的加工按钮名称，例如熔炉使用“熔炼”。为空时界面使用默认的制作名称。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("action_name")]
    public ResourceRef ActionName { get; set; } = new();

    /// <summary>
    /// <para>
    /// How this station chooses recipes: <c>list</c> shows a recipe list, while
    /// <c>auto</c> selects the best matching recipe from the input zones.
    /// </para>
    /// <para>
    /// 该加工站如何选择配方：<c>list</c> 显示配方列表，<c>auto</c> 根据输入区自动
    /// 匹配最佳配方。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("recipe_selection")]
    public string RecipeSelection { get; set; } = "list";

    /// <summary>
    /// <para>
    /// Whether automatic recipe selection starts jobs without a button click. This is
    /// only used together with <c>recipe_selection = "auto"</c>.
    /// </para>
    /// <para>
    /// 自动选择配方后是否直接开始任务，不需要点击按钮。仅在
    /// <c>recipe_selection = "auto"</c> 时生效。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("auto_start")]
    public bool AutoStart { get; set; }

    /// <summary>
    /// <para>The storage zones of this station, in display order.</para>
    /// <para>该加工站的存储区，按显示顺序排列。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("zones")]
    public List<StationZoneResource> Zones { get; set; } = [];

    /// <summary>
    /// <para>
    /// Maximum number of delayed jobs this station can hold, including the job that is
    /// currently running. Values below one are treated as one.
    /// </para>
    /// <para>
    /// 该加工站最多可以排队的延迟任务数量，包含正在执行的任务。小于 1 的值按 1 处理。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("queue_size")]
    public int QueueSize { get; set; } = 1;

    /// <summary>
    /// <para>
    /// Tag of items accepted by the fuel zone. Every delayed or instant operation consumes
    /// <see cref="FuelCount"/> matching items when the station has a fuel zone.
    /// </para>
    /// <para>
    /// 燃料区接受的物品标签。加工站拥有燃料区时，每次操作都会消耗
    /// <see cref="FuelCount"/> 个匹配物品。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("fuel_tag")]
    public string FuelTag { get; set; } = "fuel";

    /// <summary>
    /// <para>Number of fuel items consumed per operation.</para>
    /// <para>每次操作消耗的燃料数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("fuel_count")]
    public int FuelCount { get; set; } = 1;

    /// <summary>
    /// <para>
    /// Legacy single storage area size. It is only used when <see cref="Zones"/> is
    /// empty. Zero means the station reads and writes the player inventory.
    /// </para>
    /// <para>
    /// 旧版单一存储区大小。仅在 <see cref="Zones"/> 为空时使用。为 0 表示加工站直接
    /// 读写玩家物品栏。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("storage_slots")]
    public int StorageSlots { get; set; }

    /// <summary>
    /// <para>Legacy number of slots per row in the storage grid.</para>
    /// <para>旧版存储区每行的槽位数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("storage_columns")]
    public int StorageColumns { get; set; } = 3;

    /// <summary>
    /// <para>Whether this station reads and writes the player inventory instead of its own zones.</para>
    /// <para>该加工站是否直接读写玩家物品栏，而不是使用自己的存储区。</para>
    /// </summary>
    public bool UsesPlayerInventory => GetEffectiveZones().Count == 0;

    /// <summary>
    /// <para>Maximum number of jobs kept by this station. Always at least one.</para>
    /// <para>该加工站保留的最大任务数量，至少为 1。</para>
    /// </summary>
    public int EffectiveQueueSize => System.Math.Max(1, QueueSize);

    /// <summary>
    /// <para>Whether this station automatically selects the best matching recipe.</para>
    /// <para>该加工站是否自动选择最佳匹配配方。</para>
    /// </summary>
    public bool IsAutoRecipeSelection =>
        string.Equals(RecipeSelection?.Trim(), "auto", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// <para>Whether automatic recipes are started without a manual click.</para>
    /// <para>自动配方是否无需手动点击即可开始。</para>
    /// </summary>
    public bool AutoStartsAutomatically => IsAutoRecipeSelection && AutoStart;

    /// <summary>
    /// <para>
    /// Resolve the configured zones. When no zones are configured, the legacy
    /// <see cref="StorageSlots"/> fields are converted into one storage zone.
    /// </para>
    /// <para>
    /// 解析配置的存储区。未配置存储区时，会把旧版 <see cref="StorageSlots"/> 字段转换
    /// 为一个存储区。
    /// </para>
    /// </summary>
    public IReadOnlyList<StationZoneResource> GetEffectiveZones()
    {
        if (Zones.Count > 0)
        {
            return Zones;
        }

        if (StorageSlots <= 0)
        {
            return Array.Empty<StationZoneResource>();
        }

        return
        [
            new StationZoneResource
            {
                Id = "storage",
                Role = StationZoneRoles.Storage,
                Slots = StorageSlots,
                Columns = StorageColumns
            }
        ];
    }

    /// <summary>
    /// <para>Whether a fuel zone is configured.</para>
    /// <para>是否配置了燃料区。</para>
    /// </summary>
    public bool HasFuelZone =>
        GetEffectiveZones().Any(zone => zone.GetRole() == StationZoneRole.Fuel);

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        if (!string.IsNullOrEmpty(ActionName.ResourceId) ||
            !string.IsNullOrEmpty(ActionName.ResourceType))
        {
            ActionName.RequesterPackId = selfPackId;
        }

        foreach (var zone in Zones)
        {
            if (!string.IsNullOrEmpty(zone.DisplayName.ResourceId) ||
                !string.IsNullOrEmpty(zone.DisplayName.ResourceType))
            {
                zone.DisplayName.RequesterPackId = selfPackId;
            }

            foreach (var acceptedItem in zone.AcceptItems)
            {
                if (!string.IsNullOrEmpty(acceptedItem.ResourceId) ||
                    !string.IsNullOrEmpty(acceptedItem.ResourceType))
                {
                    acceptedItem.RequesterPackId = selfPackId;
                }
            }
        }
    }
}

/// <summary>
/// <para>The storage areas a station can expose.</para>
/// <para>加工站可以提供的存储区类型。</para>
/// </summary>
public enum StationZoneRole
{
    /// <summary>
    /// <para>Items used when matching and consuming recipes.</para>
    /// <para>用于匹配和消耗配方的物品。</para>
    /// </summary>
    Input,

    /// <summary>
    /// <para>Items consumed as fuel for each operation.</para>
    /// <para>每次操作消耗的燃料物品。</para>
    /// </summary>
    Fuel,

    /// <summary>
    /// <para>Items produced by recipes.</para>
    /// <para>配方产出的物品。</para>
    /// </summary>
    Output,

    /// <summary>
    /// <para>Passive storage that is neither read nor written by recipes.</para>
    /// <para>不参与配方读写的普通存储。</para>
    /// </summary>
    Storage,

    /// <summary>
    /// <para>A held creature capsule used by the creature editor.</para>
    /// <para>生物编辑站台使用的生物胶囊槽。</para>
    /// </summary>
    Capsule
}

/// <summary>
/// <para>String names used by <see cref="StationZoneResource.Role"/> in TOML files.</para>
/// <para>TOML 文件中 <see cref="StationZoneResource.Role"/> 使用的字符串名称。</para>
/// </summary>
public static class StationZoneRoles
{
    public const string Input = "input";
    public const string Fuel = "fuel";
    public const string Output = "output";
    public const string Storage = "storage";
    public const string Capsule = "capsule";
}

/// <summary>
/// <para>One storage area of a station.</para>
/// <para>加工站的一个存储区。</para>
/// </summary>
[UsedImplicitly]
public class StationZoneResource
{
    /// <summary>
    /// <para>Stable identifier used by logs and future save data.</para>
    /// <para>用于日志和未来存档数据的稳定标识。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// <para>Zone role: input, fuel, output or storage.</para>
    /// <para>存储区角色：input、fuel、output 或 storage。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("role")]
    public string Role { get; set; } = StationZoneRoles.Storage;

    /// <summary>
    /// <para>Number of item slots in this zone. Used as the initial size when the new slot fields are omitted.</para>
    /// <para>该存储区的物品槽数量。未配置新槽位字段时作为初始大小。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("slots")]
    public int Slots { get; set; } = 1;

    /// <summary>
    /// <para>Number of slots visible when the zone is created. Falls back to <see cref="Slots"/>.</para>
    /// <para>存储区创建时显示的槽位数量。未设置时回退到 <see cref="Slots"/>。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("min_slots")]
    public int MinSlots { get; set; }

    /// <summary>
    /// <para>Maximum number of slots this zone may expand to. Falls back to the minimum size.</para>
    /// <para>该存储区最多可以扩充到的槽位数量。未设置时等于最小数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_slots")]
    public int MaxSlots { get; set; }

    /// <summary>
    /// <para>Number of slots added each time the zone expands. Always at least one.</para>
    /// <para>每次扩充时增加的槽位数量，至少为 1。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("grow_step")]
    public int GrowStep { get; set; } = 1;

    /// <summary>
    /// <para>
    /// Whether this zone grows when every currently visible slot is occupied.
    /// </para>
    /// <para>
    /// 当前所有可见槽位都放了物品后，该存储区是否自动扩充。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("auto_expand")]
    public bool AutoExpand { get; set; }

    /// <summary>
    /// <para>Number of slots per row in the UI.</para>
    /// <para>界面中每行的槽位数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("columns")]
    public int Columns { get; set; } = 3;

    /// <summary>
    /// <para>
    /// Optional localized name for the zone. When empty, the UI uses the role name.
    /// </para>
    /// <para>
    /// 可选的存储区本地化名称。为空时界面使用角色名称。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("display_name")]
    public ResourceRef DisplayName { get; set; } = new();

    /// <summary>
    /// <para>
    /// Item tags accepted by this zone. An empty list together with an empty
    /// <see cref="AcceptItems"/> means every item is accepted.
    /// </para>
    /// <para>
    /// 该存储区接受的物品标签。此列表与 <see cref="AcceptItems"/> 都为空时表示接受
    /// 所有物品。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("accept_tags")]
    public List<string> AcceptTags { get; set; } = [];

    /// <summary>
    /// <para>Specific items accepted by this zone.</para>
    /// <para>该存储区接受的具体物品。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("accept_items")]
    public List<ResourceRef> AcceptItems { get; set; } = [];

    /// <summary>
    /// <para>Resolve the initial number of visible slots.</para>
    /// <para>解析初始可见槽位数量。</para>
    /// </summary>
    public int GetMinSlots()
    {
        if (MinSlots > 0)
        {
            return MinSlots;
        }

        return Slots > 0 ? Slots : 1;
    }

    /// <summary>
    /// <para>Resolve the maximum number of slots.</para>
    /// <para>解析最大槽位数量。</para>
    /// </summary>
    public int GetMaxSlots()
    {
        var min = GetMinSlots();
        if (MaxSlots > 0)
        {
            return System.Math.Max(min, MaxSlots);
        }

        return min;
    }

    /// <summary>
    /// <para>Resolve the expansion step.</para>
    /// <para>解析扩充步长。</para>
    /// </summary>
    public int GetGrowStep()
    {
        return System.Math.Max(1, GrowStep);
    }

    /// <summary>
    /// <para>Whether this zone can grow from its minimum to its maximum size.</para>
    /// <para>该存储区是否可以从最小大小扩充到最大大小。</para>
    /// </summary>
    public bool CanExpand => AutoExpand && GetMaxSlots() > GetMinSlots();

    /// <summary>
    /// <para>Parse the configured role. Unknown values fall back to passive storage.</para>
    /// <para>解析配置的角色。未知值回退为普通存储。</para>
    /// </summary>
    public StationZoneRole GetRole()
    {
        return Role.Trim().ToLowerInvariant() switch
        {
            StationZoneRoles.Input or "recipe_input" => StationZoneRole.Input,
            StationZoneRoles.Fuel => StationZoneRole.Fuel,
            StationZoneRoles.Output or "recipe_output" => StationZoneRole.Output,
            StationZoneRoles.Capsule => StationZoneRole.Capsule,
            _ => StationZoneRole.Storage
        };
    }

    /// <summary>
    /// <para>Whether this zone accepts an item. Tags and explicit items are combined with OR.</para>
    /// <para>该存储区是否接受某个物品。标签与显式物品之间是“或”的关系。</para>
    /// </summary>
    public bool Accepts(ItemResource item)
    {
        if (AcceptTags.Count == 0 && AcceptItems.Count == 0)
        {
            return true;
        }

        foreach (var tag in AcceptTags)
        {
            if (item.HasTag(tag))
            {
                return true;
            }
        }

        foreach (var acceptedItem in AcceptItems)
        {
            if (string.IsNullOrEmpty(acceptedItem.ResourceId))
            {
                continue;
            }

            if (string.Equals(item.ResourceId, acceptedItem.ResourceId, StringComparison.Ordinal) &&
                (string.IsNullOrEmpty(acceptedItem.TargetPackId) ||
                 string.Equals(item.PackId, acceptedItem.TargetPackId, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }
}
