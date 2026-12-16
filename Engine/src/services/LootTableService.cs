using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>Rolls item drops from data-pack loot tables.</para>
/// <para>根据数据包战利品表抽取物品掉落。</para>
/// </summary>
public static class LootTableService
{
    /// <summary>
    /// <para>Roll every entry in a loot table and merge identical results.</para>
    /// <para>抽取战利品表的所有条目，并合并相同物品。</para>
    /// </summary>
    public static IReadOnlyList<BaseItem> Roll(AppContext appContext, ResourceRef tableReference)
    {
        var itemFactory = appContext.ItemFactory;
        if (itemFactory == null)
        {
            return Array.Empty<BaseItem>();
        }

        var table = appContext.DataRepository.Get<LootTableResource>(tableReference);
        if (table == null || table.Entries.Count == 0)
        {
            return Array.Empty<BaseItem>();
        }

        var totalWeight = table.Entries
            .Where(static entry => entry.Weight > 0.0F)
            .Sum(static entry => entry.Weight);
        if (totalWeight <= 0.0F)
        {
            return Array.Empty<BaseItem>();
        }

        var rollsMin = System.Math.Max(0, table.RollsMin);
        var rollsMax = System.Math.Max(rollsMin, table.RollsMax);
        var rolls = Random.Shared.Next(rollsMin, rollsMax + 1);
        var result = new List<BaseItem>();

        for (var roll = 0; roll < rolls; roll++)
        {
            var pick = Random.Shared.NextSingle() * totalWeight;
            LootEntryResource? selected = null;
            foreach (var entry in table.Entries)
            {
                if (entry.Weight <= 0.0F)
                {
                    continue;
                }

                pick -= entry.Weight;
                if (pick <= 0.0F)
                {
                    selected = entry;
                    break;
                }
            }

            if (selected == null)
            {
                continue;
            }

            var minCount = System.Math.Max(1, selected.MinCount);
            var maxCount = System.Math.Max(minCount, selected.MaxCount);
            var count = Random.Shared.Next(minCount, maxCount + 1);
            var existing = result.FirstOrDefault(stack =>
                stack.DefinitionRef.TargetPackId == selected.Item.TargetPackId &&
                stack.DefinitionRef.ResourceId == selected.Item.ResourceId);
            if (existing != null)
            {
                existing.Count += count;
                continue;
            }

            var item = itemFactory.Create(appContext, selected.Item, count);
            if (item != null)
            {
                result.Add(item);
            }
        }

        return result;
    }
}
