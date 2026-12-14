using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Factions;

/// <summary>
/// <para>
/// Resolves faction relationships from data-pack resources. A creature can belong to several
/// factions; hostile relations take precedence over friendly ones, then neutral.
/// </para>
/// <para>
/// 从数据包资源解析阵营关系。一个生物可以属于多个阵营；敌对关系优先于友好关系，最后才是中立。
/// </para>
/// </summary>
public static class FactionService
{
    /// <summary>
    /// <para>Resolve the aggregate relationship between two faction lists.</para>
    /// <para>解析两组阵营成员之间的聚合关系。</para>
    /// </summary>
    public static FactionStance GetRelationship(DataRepository repository,
        IReadOnlyList<ResourceRef>? left, IReadOnlyList<ResourceRef>? right)
    {
        if (left is not { Count: > 0 } || right is not { Count: > 0 })
        {
            return FactionStance.Neutral;
        }

        var result = FactionStance.Neutral;
        foreach (var leftFaction in left)
        {
            if (!leftFaction.IsValid)
            {
                continue;
            }

            foreach (var rightFaction in right)
            {
                if (!rightFaction.IsValid)
                {
                    continue;
                }

                var stance = GetPairStance(repository, leftFaction, rightFaction);
                if (stance == FactionStance.Hostile)
                {
                    return FactionStance.Hostile;
                }

                if (stance == FactionStance.Friendly)
                {
                    result = FactionStance.Friendly;
                }
            }
        }

        return result;
    }

    /// <summary>
    /// <para>Whether two faction lists are friendly to each other.</para>
    /// <para>两组阵营成员是否互相友好。</para>
    /// </summary>
    public static bool IsFriendly(DataRepository repository,
        IReadOnlyList<ResourceRef>? left, IReadOnlyList<ResourceRef>? right)
    {
        return GetRelationship(repository, left, right) == FactionStance.Friendly;
    }

    /// <summary>
    /// <para>Whether two faction lists are hostile to each other.</para>
    /// <para>两组阵营成员是否互相敌对。</para>
    /// </summary>
    public static bool IsHostile(DataRepository repository,
        IReadOnlyList<ResourceRef>? left, IReadOnlyList<ResourceRef>? right)
    {
        return GetRelationship(repository, left, right) == FactionStance.Hostile;
    }

    private static FactionStance GetPairStance(DataRepository repository,
        ResourceRef left, ResourceRef right)
    {
        if (IsSameFaction(left, right))
        {
            return FactionStance.Friendly;
        }

        var leftToRight = GetDeclaredStance(repository, left, right);
        var rightToLeft = GetDeclaredStance(repository, right, left);
        if (leftToRight == FactionStance.Hostile || rightToLeft == FactionStance.Hostile)
        {
            return FactionStance.Hostile;
        }

        return leftToRight == FactionStance.Friendly || rightToLeft == FactionStance.Friendly
            ? FactionStance.Friendly
            : FactionStance.Neutral;
    }

    private static FactionStance GetDeclaredStance(DataRepository repository,
        ResourceRef source, ResourceRef target)
    {
        var faction = repository.Get<FactionResource>(source);
        if (faction == null)
        {
            return FactionStance.Neutral;
        }

        var result = FactionStance.Neutral;
        foreach (var relation in faction.Relations)
        {
            if (!IsSameFaction(relation.Faction, target))
            {
                continue;
            }

            var stance = ParseStance(relation.Stance);
            if (stance == FactionStance.Hostile)
            {
                return FactionStance.Hostile;
            }

            if (stance == FactionStance.Friendly)
            {
                result = FactionStance.Friendly;
            }
        }

        return result;
    }

    private static bool IsSameFaction(ResourceRef left, ResourceRef right)
    {
        return string.Equals(left.TargetPackId, right.TargetPackId, StringComparison.Ordinal) &&
               string.Equals(left.ResourceId, right.ResourceId, StringComparison.Ordinal);
    }

    private static FactionStance ParseStance(string? value)
    {
        return value?.Trim().ToLowerInvariant() switch
        {
            "hostile" or "enemy" or "enemies" => FactionStance.Hostile,
            "friendly" or "ally" or "allies" => FactionStance.Friendly,
            _ => FactionStance.Neutral
        };
    }
}
