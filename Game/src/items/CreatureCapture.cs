using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.Ecs.Components;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>A portable snapshot of a creature stored inside a capsule item.</para>
/// <para>保存在胶囊物品中的可携带生物快照。</para>
/// </summary>
public sealed class CapturedCreatureData
{
    /// <summary>
    /// <para>The entity definition used to rebuild the creature.</para>
    /// <para>用于重建生物的实体定义。</para>
    /// </summary>
    public ResourceRef Definition { get; init; } = new();

    /// <summary>
    /// <para>Installed part resources keyed by slot path.</para>
    /// <para>按插槽路径保存的已安装部件资源。</para>
    /// </summary>
    public List<CapturedPartInstallation> Parts { get; } = [];
}

/// <summary>
/// <para>One installed part inside a captured creature.</para>
/// <para>被捕获生物中的一个已安装部件。</para>
/// </summary>
public sealed class CapturedPartInstallation
{
    /// <summary>
    /// <para>Stable slot path such as <c>body/leg_left</c>.</para>
    /// <para>稳定的插槽路径，例如 <c>body/leg_left</c>。</para>
    /// </summary>
    public string SlotPath { get; init; } = string.Empty;

    /// <summary>
    /// <para>The installed part resource.</para>
    /// <para>安装在该插槽中的部件资源。</para>
    /// </summary>
    public ResourceRef Part { get; init; } = new();
}

/// <summary>
/// <para>Capture, restore and refresh creature assembly snapshots.</para>
/// <para>捕获、恢复和刷新生物装配快照。</para>
/// </summary>
public static class CreatureCapture
{
    /// <summary>
    /// <para>Create a capsule snapshot from a live creature.</para>
    /// <para>从活体生物创建胶囊快照。</para>
    /// </summary>
    public static CapturedCreatureData Capture(CreatureComponent creature)
    {
        var data = new CapturedCreatureData
        {
            Definition = creature.Definition.Clone()
        };
        Refresh(data, creature);
        return data;
    }

    /// <summary>
    /// <para>Rebuild a creature from a capsule snapshot.</para>
    /// <para>从胶囊快照重建生物。</para>
    /// </summary>
    public static CreatureComponent? Restore(CapturedCreatureData data, DataRepository dataRepository)
    {
        var definition = dataRepository.Get<EntityResource>(data.Definition);
        if (definition == null)
        {
            return null;
        }

        var creature = CreatureComponent.From(definition, dataRepository);

        // The base definition may already install default parts. Clear them first so the
        // captured layout is applied exactly.
        // 基础定义可能已经安装了默认部件；先清空，确保严格应用胶囊中的布局。
        foreach (var slot in creature.Slots.ToArray())
        {
            if (slot.Installed != null)
            {
                creature.TryUnequip(slot.GetPath(), out _);
            }
        }

        // Parents must be installed before their nested slots can be resolved.
        // 父部件必须先安装，嵌套插槽才能解析。
        foreach (var part in data.Parts.OrderBy(part => SlotDepth(part.SlotPath)))
        {
            if (!part.Part.IsValid)
            {
                continue;
            }

            creature.TryEquip(part.SlotPath, part.Part, dataRepository, out _);
        }

        return creature;
    }

    /// <summary>
    /// <para>Rewrite a capsule snapshot from the current creature assembly.</para>
    /// <para>根据当前生物装配重写胶囊快照。</para>
    /// </summary>
    public static void Refresh(CapturedCreatureData data, CreatureComponent creature)
    {
        data.Parts.Clear();
        foreach (var slot in creature.Slots)
        {
            var installed = slot.Installed;
            if (installed?.Definition is not { IsValid: true } partReference)
            {
                continue;
            }

            data.Parts.Add(new CapturedPartInstallation
            {
                SlotPath = slot.GetPath(),
                Part = partReference.Clone()
            });
        }
    }

    private static int SlotDepth(string slotPath)
    {
        var depth = 0;
        foreach (var character in slotPath)
        {
            if (character == '/')
            {
                depth++;
            }
        }

        return depth;
    }
}
