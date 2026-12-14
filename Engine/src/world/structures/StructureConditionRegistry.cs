namespace GlimmerWorks.Engine.World.Structures;

/// <summary>
/// <para>Maps condition processor names to placement conditions.</para>
/// <para>把条件处理器名称映射到放置条件。</para>
/// </summary>
public sealed class StructureConditionRegistry
{
    private readonly Dictionary<string, IStructurePlacementCondition> _conditions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["biome"] = new BiomeStructureCondition(),
            ["height"] = new HeightStructureCondition(),
            ["spacing"] = new SpacingStructureCondition(),
            ["surface"] = new SurfaceStructureCondition(),
            ["random"] = new RandomStructureCondition()
        };

    /// <summary>
    /// <para>Find a condition processor by name. Numeric aliases are kept for old data packs.</para>
    /// <para>按名称查找条件处理器。为旧数据包保留数字别名。</para>
    /// </summary>
    public IStructurePlacementCondition? Find(string? processor)
    {
        if (string.IsNullOrWhiteSpace(processor))
        {
            return null;
        }

        var normalized = processor.Trim();
        return normalized switch
        {
            "1" => _conditions.GetValueOrDefault("biome"),
            "2" => _conditions.GetValueOrDefault("height"),
            "3" => _conditions.GetValueOrDefault("spacing"),
            "4" => _conditions.GetValueOrDefault("surface"),
            "5" => _conditions.GetValueOrDefault("random"),
            "0" or "none" => null,
            _ => _conditions.GetValueOrDefault(normalized)
        };
    }

    /// <summary>
    /// <para>Register or replace a condition processor.</para>
    /// <para>注册或替换一个条件处理器。</para>
    /// </summary>
    public void Register(string processor, IStructurePlacementCondition condition)
    {
        if (string.IsNullOrWhiteSpace(processor) || condition == null)
        {
            throw new ArgumentException("Processor name and condition are required.", nameof(processor));
        }

        _conditions[processor.Trim()] = condition;
    }
}
