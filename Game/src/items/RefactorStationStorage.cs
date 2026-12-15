using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Items.Abilities;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Station storage used by the refactor table. Slot 0 holds one composable item and
/// the remaining slots hold the ability items being edited.
/// </para>
/// <para>
/// 重构台使用的站台存储。第一个槽位放置一个可组合物品，其余槽位放置正在编辑的能力物品。
/// </para>
/// </summary>
public sealed class RefactorStationStorage : StationStorage
{
    public const string ComposableZoneId = "composable";
    public const string ModulesZoneId = "modules";

    public RefactorStationStorage(StationResource definition,
        IReadOnlyList<StationZoneResource> zones, GameAppContext appContext)
        : base(definition, zones, appContext)
    {
    }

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

        return zone.Id switch
        {
            ComposableZoneId => stack is ComposableItem,
            ModulesZoneId => stack is AbilityItem { Count: 1 },
            _ => base.CanAccept(slotIndex, stack)
        };
    }

    /// <summary>
    /// <para>
    /// Create a save snapshot without the draft module slots. Unsaved modules must not be
    /// written to the save file, otherwise reopening the station would duplicate them.
    /// </para>
    /// <para>
    /// 创建不包含草稿子模块槽的存档快照。未保存的子模块不能写进存档，否则重新打开
    /// 重构台时会重复。
    /// </para>
    /// </summary>
    public BaseItem?[] CreateSaveSnapshot()
    {
        var snapshot = GetSlotSnapshot();
        var moduleZone = Zones.FirstOrDefault(zone => zone.Id == ModulesZoneId);
        if (moduleZone == null)
        {
            return snapshot;
        }

        for (var offset = 0; offset < moduleZone.SlotCount; offset++)
        {
            snapshot[moduleZone.Offset + offset] = null;
        }

        return snapshot;
    }
}
